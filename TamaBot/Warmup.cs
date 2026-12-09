using System.Diagnostics;
using Core = RoboFotbal.Core;

namespace TamaBot;

/// <summary>
/// Zahřátí před zápasem: první rozhodnutí čerstvého procesu trvalo přes 100 ms (překlad JIT), takže rozhodčí
/// zahodil akci kroku 0. Před připojením se proto mozek nechá chvíli hrát v místní fyzice proti soupeři,
/// který jen jede za míčem a kope ho k naší brance.
/// </summary>
public static class Warmup
{
    public static void Run(string brainName, double maxSeconds = 4, int steps = 700)
    {
        var brain = BrainFactory.Create(brainName);
        if (brain == null) return;
        var clock = Stopwatch.StartNew();
        var coreCfg = Core.MatchConfig.Default(3);
        var cfg = new MatchConfig();
        if (cfg.Me.Length != 3) { cfg.Me = [new(), new(), new()]; cfg.Opp = [new(), new(), new()]; }
        brain.StartMatch(cfg, 12345);
        var s = default(Core.MatchState);
        Core.Sim.Reset(ref s, 12345, coreCfg);
        int n = coreCfg.TeamSize, delay = coreCfg.ObsDelay;
        var hist = new Core.MatchState[delay + 1];
        var acts = new Core.PlayerAction[coreCfg.PlayerCount];
        double worst = 0, last = 0;
        int done = 0;
        while (!s.IsOver && done < steps && clock.Elapsed.TotalSeconds < maxSeconds)
        {
            int step = s.Step;
            hist[step % (delay + 1)] = s;
            var obs = hist[Math.Max(0, step - delay) % (delay + 1)];
            long t0 = Stopwatch.GetTimestamp();
            var mine = brain.Decide(SimBridge.FromSim(in obs, step));
            last = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
            if (done > 0 && last > worst) worst = last;
            Array.Clear(acts);
            for (int i = 0; i < n && i < mine.Length; i++) acts[i] = SimBridge.ToCore(in mine[i]);
            for (int p = n; p < 2 * n; p++)
            {
                double dx = s.BallX - s.X(p), dy = s.BallY - s.Y(p);
                double d = Math.Sqrt(dx * dx + dy * dy) + 1e-9;
                var act = new PlayerAction { Accel = new Vec(15 * dx / d, 15 * dy / d), Kick = d < 0.95 ? new Kick { Dir = new Vec(-1, 0), Power = 20 } : null };
                acts[p] = SimBridge.ToCore(in act);
            }
            Core.Sim.Step(ref s, coreCfg, acts);
            done++;
        }
        Log.Info($"Zahřátí: {done} kroků za {clock.Elapsed.TotalSeconds:0.0} s, nejdelší rozhodování po prvním kroku {worst:0.0} ms");
    }
}
