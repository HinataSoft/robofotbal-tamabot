using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace TamaBot;

/// <summary>Co se v kroku doopravdy stalo s jedním hráčem; zná to jen lokální aréna (ne živý zápas).</summary>
public struct TruthAction
{
    /// <summary>Zrychlení, které fyzika použila (po oříznutí).</summary>
    public Vec Accel;
    /// <summary>Kop se v tomto kroku provedl.</summary>
    public bool Kicked;
    /// <summary>V tomto kroku platilo zrychlení výbušnosti.</summary>
    public bool Burst;
}

/// <summary>
/// Záznam jednoho zápasu z pohledu bota: řádky JSON (volitelně gzip podle přípony .gz). Zprávy serveru i odpovědi bota
/// se ukládají doslova, takže záznam je bezztrátový a rozhodování z něj lze přehrát.
/// Řádky: meta (jednou), in (zpráva od serveru), out (odpověď bota), truth (jen aréna: skutečné akce soupeře).
/// </summary>
public sealed class MatchLogWriter : IDisposable
{
    public const int FormatVersion = 1;

    readonly StreamWriter _w;
    readonly Stopwatch _clock = Stopwatch.StartNew();
    readonly StringBuilder _sb = new(1024);

    public string Path { get; }

    public MatchLogWriter(string path)
    {
        Path = path;
        var dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        Stream fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 16);
        if (path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)) fs = new GZipStream(fs, CompressionLevel.Fastest);
        _w = new StreamWriter(fs, new UTF8Encoding(false)) { NewLine = "\n" };
    }

    public void Meta(string source, string bot, string brain, ulong seed)
    {
        _sb.Clear();
        _sb.Append("{\"t\":\"meta\",\"v\":").Append(FormatVersion)
            .Append(",\"source\":").Append(JsonSerializer.Serialize(source))
            .Append(",\"bot\":").Append(JsonSerializer.Serialize(bot))
            .Append(",\"brain\":").Append(JsonSerializer.Serialize(brain))
            .Append(",\"seed\":\"").Append(seed.ToString(CultureInfo.InvariantCulture)).Append('"')
            .Append(",\"startedUtc\":\"").Append(DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)).Append("\"}");
        _w.WriteLine(_sb);
    }

    /// <summary>Zpráva od serveru (config, state, end) doslova.</summary>
    public void In(string rawJson)
    {
        _sb.Clear();
        _sb.Append("{\"t\":\"in\",\"ms\":").Append(Ms()).Append(",\"m\":").Append(rawJson).Append('}');
        _w.WriteLine(_sb);
    }

    /// <summary>Odpověď bota (action) doslova a doba rozhodování.</summary>
    public void Out(string rawJson, double thinkMs)
    {
        _sb.Clear();
        _sb.Append("{\"t\":\"out\",\"ms\":").Append(Ms())
            .Append(",\"think\":").Append(thinkMs.ToString("0.###", CultureInfo.InvariantCulture))
            .Append(",\"m\":").Append(rawJson).Append('}');
        _w.WriteLine(_sb);
    }

    /// <summary>Jen aréna: co soupeřovi hráči v kroku step skutečně udělali (v pohledu bota).</summary>
    public void Truth(int step, ReadOnlySpan<TruthAction> opp)
    {
        _sb.Clear();
        _sb.Append("{\"t\":\"truth\",\"step\":").Append(step).Append(",\"opp\":[");
        for (var i = 0; i < opp.Length; i++)
        {
            if (i > 0) _sb.Append(',');
            _sb.Append("{\"ax\":").Append(Wire.Num(opp[i].Accel.X)).Append(",\"ay\":").Append(Wire.Num(opp[i].Accel.Y));
            if (opp[i].Kicked) _sb.Append(",\"kicked\":true");
            if (opp[i].Burst) _sb.Append(",\"burst\":true");
            _sb.Append('}');
        }
        _sb.Append("]}");
        _w.WriteLine(_sb);
    }

    string Ms() => _clock.Elapsed.TotalMilliseconds.ToString("0.###", CultureInfo.InvariantCulture);

    public void Dispose() => _w.Dispose();
}

/// <summary>Načtený záznam zápasu.</summary>
public sealed class MatchLog
{
    public string Path = "";
    public string Source = "";
    public string Bot = "";
    public string BrainName = "";
    public ulong Seed;
    public MatchConfig Config = new();
    /// <summary>Všechna pozorování v pořadí, jak přišla (na začátku zápasu se stejný krok opakuje, dokud nenaběhne zpoždění).</summary>
    public List<GameState> States = [];
    /// <summary>Odeslané akce podle kroku, pro který platí (pole step zprávy action).</summary>
    public Dictionary<int, PlayerAction[]> Sent = [];
    public Dictionary<int, double> ThinkMs = [];
    /// <summary>Jen aréna: skutečné akce soupeře podle kroku.</summary>
    public Dictionary<int, TruthAction[]> OppTruth = [];
    public int[]? FinalScore;
    public string? EndReason;

    Dictionary<int, GameState>? _byStep;

    /// <summary>Pozorování kroku step, nebo null (poslední kroky zápasu už nepřijdou).</summary>
    public GameState? Observed(int step)
    {
        if (_byStep == null)
        {
            _byStep = [];
            foreach (var s in States) _byStep.TryAdd(s.Step, s);
        }
        return _byStep.GetValueOrDefault(step);
    }

    public int LastObservedStep => States.Count == 0 ? -1 : States[^1].Step;

    public static MatchLog Read(string path)
    {
        var log = new MatchLog { Path = path };
        Stream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16);
        if (path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)) fs = new GZipStream(fs, CompressionMode.Decompress);
        using var r = new StreamReader(fs, Encoding.UTF8);
        try
        {
            while (r.ReadLine() is { } line)
            {
                if (line.Length == 0) continue;
                using var doc = JsonDocument.Parse(line);
                log.Add(doc.RootElement);
            }
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException or EndOfStreamException)
        {
            // useknutý záznam (pád nebo přerušení uprostřed zápasu): bereme, co se načetlo
        }
        return log;
    }

    void Add(JsonElement e)
    {
        switch (e.GetProperty("t").GetString())
        {
            case "meta":
                Source = e.GetProperty("source").GetString() ?? "";
                Bot = e.GetProperty("bot").GetString() ?? "";
                BrainName = e.GetProperty("brain").GetString() ?? "";
                Seed = ulong.Parse(e.GetProperty("seed").GetString() ?? "0", CultureInfo.InvariantCulture);
                break;
            case "in":
                var m = e.GetProperty("m");
                switch (m.TryGetProperty("type", out var t) ? t.GetString() : null)
                {
                    case "config": Config = MatchConfig.Parse(m); break;
                    case "state": States.Add(GameState.Parse(m)); break;
                    case "end":
                        if (m.TryGetProperty("score", out var sc)) FinalScore = [sc[0].GetInt32(), sc[1].GetInt32()];
                        EndReason = m.TryGetProperty("reason", out var rs) ? rs.ToString() : null;
                        break;
                }
                break;
            case "out":
                var o = e.GetProperty("m");
                if (o.TryGetProperty("type", out var ot) && ot.GetString() == "action")
                {
                    int step = o.GetProperty("step").GetInt32();
                    Sent[step] = Wire.ParseActions(o.GetProperty("actions"));
                    if (e.TryGetProperty("think", out var th)) ThinkMs[step] = th.GetDouble();
                }
                break;
            case "truth":
                var arr = e.GetProperty("opp");
                var tr = new TruthAction[arr.GetArrayLength()];
                for (var i = 0; i < tr.Length; i++)
                {
                    var a = arr[i];
                    tr[i].Accel = new Vec(a.GetProperty("ax").GetDouble(), a.GetProperty("ay").GetDouble());
                    tr[i].Kicked = a.TryGetProperty("kicked", out var k) && k.ValueKind == JsonValueKind.True;
                    tr[i].Burst = a.TryGetProperty("burst", out var b) && b.ValueKind == JsonValueKind.True;
                }
                OppTruth[e.GetProperty("step").GetInt32()] = tr;
                break;
        }
    }

    /// <summary>Soubory záznamů: jeden soubor, nebo všechny *.jsonl a *.jsonl.gz ve složce (i v podsložkách).</summary>
    public static IEnumerable<string> Files(string path)
    {
        if (File.Exists(path)) return [path];
        if (!Directory.Exists(path)) throw new FileNotFoundException($"Záznam ani složka neexistuje: {path}");
        return Directory.EnumerateFiles(path, "*.jsonl*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".jsonl", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".jsonl.gz", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f, StringComparer.Ordinal);
    }
}
