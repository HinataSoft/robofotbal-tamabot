using System.Buffers;
using System.Diagnostics;
using System.Globalization;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace TamaBot;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Console.OutputEncoding = new UTF8Encoding(false);

        string url = "wss://hinata.cz/robofotbal/play";
        string name = "tamabot";
        string? opponent = null;
        int? matches = null;
        bool stdio = false;
        string? logDir = "logs";
        ulong? seed = null;
        string brainName = BrainFactory.Default;
        bool warmup = true;

        for (var i = 0; i < args.Length; i++)
        {
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"Chybí hodnota pro {args[i]}");
            switch (args[i])
            {
                case "--url": url = Next(); break;
                case "--name": name = Next(); break;
                case "--opponent": opponent = Next(); break;
                case "--matches": matches = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--stdio": stdio = true; break;
                case "--log": logDir = Next(); break;
                case "--no-log": logDir = null; break;
                case "--brain": brainName = Next(); break;
                case "--no-warmup": warmup = false; break;
                case "--seed": seed = ulong.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "-h" or "--help":
                    Console.Error.WriteLine("TamaBot [--url wss://…] [--name jméno] [--opponent kiwi-v9] [--matches N] [--stdio] [--log složka | --no-log] [--seed N] [--brain v3|v3b|v2|v1 (výchozí v3), i v3:Klíč=hodnota,…] [--no-warmup]");
                    return 0;
                default:
                    Console.Error.WriteLine($"Neznámý přepínač: {args[i]}");
                    return 2;
            }
        }

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

        try
        {
            if (warmup)
            {
                try { Warmup.Run(brainName); }
                catch (Exception ex) { Log.Info($"Zahřátí selhalo: {ex.Message}"); }
            }
            ITransport transport = stdio ? new StdioTransport() : await WsTransport.ConnectAsync(url, cts.Token);
            await using (transport)
            {
                var runner = new BotRunner(transport, BrainFactory.Create(brainName) ?? throw new ArgumentException($"Neznámý mozek {brainName}"), brainName, logDir, seed);
                await runner.RunAsync(name, opponent, matches, cts.Token);
            }
            return 0;
        }
        catch (OperationCanceledException)
        {
            Log.Info("Přerušeno.");
            return 1;
        }
        catch (Exception ex)
        {
            Log.Info($"Chyba: {ex}");
            return 1;
        }
    }
}

static class Log
{
    public static void Info(string msg) => Console.Error.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] {msg}");
}

public interface ITransport : IAsyncDisposable
{
    /// <summary>Další textová zpráva, nebo null při zavření spojení.</summary>
    Task<string?> ReceiveAsync(CancellationToken ct);
    Task SendAsync(string text, CancellationToken ct);
}

sealed class WsTransport : ITransport
{
    readonly ClientWebSocket _ws;
    readonly ArrayBufferWriter<byte> _buf = new(64 * 1024);

    WsTransport(ClientWebSocket ws) => _ws = ws;

    public static async Task<WsTransport> ConnectAsync(string url, CancellationToken ct)
    {
        var ws = new ClientWebSocket();
        ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);
        Log.Info($"Připojuji se k {url} …");
        await ws.ConnectAsync(new Uri(url), ct);
        Log.Info("Připojeno.");
        return new WsTransport(ws);
    }

    public async Task<string?> ReceiveAsync(CancellationToken ct)
    {
        _buf.Clear();
        while (true)
        {
            var mem = _buf.GetMemory(16 * 1024);
            var r = await _ws.ReceiveAsync(mem, ct);
            if (r.MessageType == WebSocketMessageType.Close)
            {
                Log.Info($"Server zavřel spojení: {_ws.CloseStatus} {_ws.CloseStatusDescription}");
                try { await _ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None); } catch { }
                return null;
            }
            _buf.Advance(r.Count);
            if (r.EndOfMessage) return Encoding.UTF8.GetString(_buf.WrittenSpan);
        }
    }

    public Task SendAsync(string text, CancellationToken ct) =>
        _ws.SendAsync(new ReadOnlyMemory<byte>(Encoding.UTF8.GetBytes(text)), WebSocketMessageType.Text, true, ct).AsTask();

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_ws.State == WebSocketState.Open)
            {
                using var t = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", t.Token);
            }
        }
        catch { }
        _ws.Dispose();
    }
}

/// <summary>Režim procesu u rozhodčího: jedna zpráva = jeden řádek na stdin/stdout.</summary>
sealed class StdioTransport : ITransport
{
    readonly TextReader _in = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
    readonly TextWriter _out = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };

    public async Task<string?> ReceiveAsync(CancellationToken ct) => await _in.ReadLineAsync(ct);
    public Task SendAsync(string text, CancellationToken ct) => _out.WriteLineAsync(text.AsMemory(), ct);
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

sealed class BotRunner(ITransport transport, IBrain brain, string brainName, string? logDir, ulong? fixedSeed)
{
    MatchConfig _cfg = new();
    MatchLogWriter? _log;
    string _name = "";
    int _matchNo;
    int _states;
    long _maxThinkTicks;

    public async Task RunAsync(string name, string? opponent, int? matches, CancellationToken ct)
    {
        _name = name;
        try
        {
            await transport.SendAsync(Wire.Hello(name, opponent, matches), ct);

            while (await transport.ReceiveAsync(ct) is { } msg)
            {
                using var doc = JsonDocument.Parse(msg);
                var root = doc.RootElement;
                var type = root.TryGetProperty("type", out var t) ? t.GetString() : null;
                switch (type)
                {
                    case "state":
                        await OnState(root, msg, ct);
                        break;
                    case "config":
                        OnConfig(root, msg);
                        break;
                    case "end":
                        _log?.In(msg);
                        CloseLog();
                        var score = root.TryGetProperty("score", out var s) ? $"{s[0]}:{s[1]}" : "?";
                        var reason = root.TryGetProperty("reason", out var r) ? r.ToString() : "";
                        Log.Info($"Konec zápasu #{_matchNo}: {score} ({reason}), stavů {_states}, nejdelší rozhodování {_maxThinkTicks * 1000.0 / Stopwatch.Frequency:0.0} ms");
                        break;
                    case "pong":
                        break;
                    default:
                        Log.Info($"Zpráva {type}: {Truncate(msg, 500)}");
                        break;
                }
            }
            Log.Info("Spojení skončilo.");
        }
        finally
        {
            CloseLog();
        }
    }

    void OnConfig(JsonElement root, string msg)
    {
        CloseLog();
        _cfg = MatchConfig.Parse(root);
        _matchNo++;
        _states = 0;
        _maxThinkTicks = 0;
        // Seed řídí náhodu mozku; je v záznamu, aby šlo rozhodování přehrát.
        ulong seed = fixedSeed ?? BitConverter.ToUInt64(System.Security.Cryptography.RandomNumberGenerator.GetBytes(8));
        if (logDir != null)
        {
            try
            {
                var file = $"{DateTime.Now:yyyyMMdd-HHmmss}_{Safe(_cfg.Opponent)}_{Safe(_cfg.MatchId)}.jsonl.gz";
                _log = new MatchLogWriter(Path.Combine(logDir, file));
                _log.Meta("live", _name, brainName, seed);
                _log.In(msg);
            }
            catch (Exception ex)
            {
                Log.Info($"Záznam zápasu se nepodařilo otevřít: {ex.Message}");
                _log = null;
            }
        }
        brain.StartMatch(_cfg, seed);
        Log.Info($"Zápas #{_matchNo} {_cfg.MatchId}, soupeř {_cfg.Opponent}, pravidla {_cfg.Rules}, hráčů {_cfg.Me.Length}" +
                 (_log != null ? $", záznam {_log.Path}" : ""));
    }

    async Task OnState(JsonElement root, string msg, CancellationToken ct)
    {
        var t0 = Stopwatch.GetTimestamp();
        var state = GameState.Parse(root);
        var actions = brain.Decide(state);
        var json = Wire.Action(state.Now, actions);
        var dt = Stopwatch.GetTimestamp() - t0;
        if (dt > _maxThinkTicks) _maxThinkTicks = dt;
        await transport.SendAsync(json, ct);
        // záznam až po odeslání, ať nezdržuje odpověď
        if (_log != null)
        {
            _log.In(msg);
            _log.Out(json, dt * 1000.0 / Stopwatch.Frequency);
        }
        if (_states++ % 200 == 0)
            Log.Info($"krok {state.Now} poločas {state.Half} skóre {state.ScoreMe}:{state.ScoreOpp} míč {state.Ball.Pos}");
    }

    void CloseLog()
    {
        try { _log?.Dispose(); } catch { }
        _log = null;
    }

    static string Safe(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s) sb.Append(char.IsLetterOrDigit(c) || c is '-' or '.' ? c : '_');
        return sb.Length == 0 ? "x" : sb.ToString();
    }

    static string Truncate(string s, int n) => s.Length <= n ? s : s[..n] + "…";
}
