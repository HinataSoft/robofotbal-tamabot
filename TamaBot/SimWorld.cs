using Core = RoboFotbal.Core;

namespace TamaBot;

/// <summary>Dráha volného míče: poloha po každém kroku a případný gól.</summary>
public sealed class BallPath
{
    /// <summary>Pos[0] = výchozí poloha, Pos[k] = poloha po k krocích.</summary>
    public Vec[] Pos = [];
    /// <summary>Krok, ve kterém míč skončil v brance (−1 = žádný gól); dráha tím končí.</summary>
    public int GoalStep = -1;
    /// <summary>Gól je náš (míč v soupeřově brance).</summary>
    public bool GoalForUs;
    public int Steps => Pos.Length - 1;
    public Vec At(int k) => Pos[Math.Min(k, Pos.Length - 1)];
}

/// <summary>
/// Dotazy mozku na referenční fyziku: stav v kroku, pro který se rozhoduje, dráha míče a zamíření kopu.
/// Spolu se SimBridge a Reconstructor jediné místo, které sahá na RoboFotbal.Core.
/// </summary>
public sealed class SimWorld
{
    readonly MatchConfig _cfg;
    readonly Core.MatchConfig _core;
    readonly int _n;

    public SimWorld(MatchConfig cfg)
    {
        _cfg = cfg;
        _core = SimBridge.ToModel(cfg);
        _n = cfg.TeamSize;
    }

    /// <summary>
    /// Stav v kroku obs.Now: nad zpožděným pozorováním se přehrají vlastní akce, které jsme mezitím odeslali
    /// (sentAt(krok), null = neznámá). Soupeř jede dál svou rychlostí, kopy soupeře neznáme.
    /// </summary>
    public GameState Predict(GameState obs, Func<int, PlayerAction[]?> sentAt)
    {
        if (obs.Now <= obs.Step) return obs;
        var s = SimBridge.ToSim(obs);
        Span<Core.PlayerAction> acts = stackalloc Core.PlayerAction[2 * _n];
        for (int step = obs.Step; step < obs.Now && !s.IsOver; step++)
        {
            acts.Clear();
            var mine = sentAt(step);
            if (mine != null)
                for (int i = 0; i < _n && i < mine.Length; i++) acts[i] = SimBridge.ToCore(mine[i]);
            Core.Sim.Step(ref s, _core, acts);
        }
        return SimBridge.FromSim(in s, obs.Now);
    }

    /// <summary>Dráha míče z dané polohy a rychlosti bez zásahu hráčů (mantinely, tyče, gól).</summary>
    public BallPath Roll(Vec pos, Vec vel, int steps)
    {
        var s = default(Core.MatchState);
        s.PlayerCount = 2 * _n;
        // hráči stranou v rozích, ať do dráhy nezasahují
        for (int p = 0; p < 2 * _n; p++)
            s.SetPlayer(p, p < _n ? -(_core.FieldHalfLength - 0.5) : _core.FieldHalfLength - 0.5, -(_core.FieldHalfWidth - 0.5) + 1.2 * (p % _n), 0, 0);
        s.SetBall(pos.X, pos.Y, vel.X, vel.Y);
        var path = new BallPath { Pos = new Vec[steps + 1] };
        path.Pos[0] = pos;
        Span<Core.PlayerAction> acts = stackalloc Core.PlayerAction[2 * _n];
        for (int k = 1; k <= steps; k++)
        {
            var ev = Core.Sim.Step(ref s, _core, acts);
            if ((ev & (Core.StepEvents.GoalL | Core.StepEvents.GoalP)) != 0)
            {
                path.GoalStep = k;
                path.GoalForUs = (ev & Core.StepEvents.GoalL) != 0;
                Array.Resize(ref path.Pos, k + 1);
                path.Pos[k] = new Vec(path.GoalForUs ? _core.FieldHalfLength + 0.3 : -(_core.FieldHalfLength + 0.3), path.Pos[k - 1].Y);
                break;
            }
            path.Pos[k] = new Vec(s.BallX, s.BallY);
        }
        return path;
    }

    /// <summary>
    /// Kop, po kterém míč poletí směrem dir (jednotkový): započte rychlost hráče, která se k míči přičítá,
    /// a deterministické stočení kopu v běhu. Náhodnou odchylku předem znát nelze. ballVel = rychlost míče po kopu.
    /// </summary>
    public Kick Aim(Vec playerVel, Vec dir, double power, PlayerConfig pc, out Vec ballVel)
    {
        // míč po kopu: w = v + power·k, chceme w ∥ dir → w = s·dir, |s·dir − v| = power
        double dv = dir.X * playerVel.X + dir.Y * playerVel.Y;
        double disc = dv * dv - (playerVel.X * playerVel.X + playerVel.Y * playerVel.Y) + power * power;
        Vec k = dir;
        if (disc > 0 && power > 1e-9)
        {
            double sLen = dv + Math.Sqrt(disc);
            k = (dir * sLen - playerVel) * (1 / power);
            k = k.Norm();
        }
        // povel c, který se po stočení trefí do k
        Vec c = k;
        double want = Math.Atan2(k.Y, k.X);
        for (int it = 0; it < 8; it++)
        {
            double ux = c.X, uy = c.Y;
            Core.Sim.KickDeviation(ref ux, ref uy, power, playerVel.X, playerVel.Y, 1 - pc.KickAccuracy, pc.MaxSpeed, pc.MaxKickPower);
            double err = want - Math.Atan2(uy, ux);
            while (err > Math.PI) err -= 2 * Math.PI;
            while (err < -Math.PI) err += 2 * Math.PI;
            if (Math.Abs(err) < 1e-9) break;
            double cs = Math.Cos(err), sn = Math.Sin(err);
            c = new Vec(c.X * cs - c.Y * sn, c.X * sn + c.Y * cs);
        }
        ballVel = (playerVel + k * power).Clamp(_cfg.BallMaxSpeed);
        return new Kick { Dir = c, Power = power };
    }
}
