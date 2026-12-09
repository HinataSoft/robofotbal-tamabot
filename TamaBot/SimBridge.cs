using Core = RoboFotbal.Core;

namespace TamaBot;

/// <summary>
/// Jediné místo, kde se bot dotýká referenční fyziky arény (RoboFotbal.Core): převody konfigurace, stavu a akcí.
/// Stav jádra je vždy v pohledu bota (my = tým L, bráníme x = −20).
/// </summary>
public static class SimBridge
{
    public const double StepSeconds = Core.Rules.Dt * Core.Rules.Substeps;

    /// <summary>
    /// Konfigurace pro vnitřní modely bota (předpověď přítomnosti, hledání, rekonstrukce): bez náhodného šumu pravidel 0.13
    /// (síla kopu, šum v běhu). Stav modelu nezná skutečný generátor náhody arény, takže losování by dalo jen libovolný vzorek;
    /// bez šumu model počítá střední dráhu míče, jako tomu bylo do 0.12.3. Šum směru (KickNoise) zůstává, jak ho mají hráči.
    /// </summary>
    public static Core.MatchConfig ToModel(MatchConfig c) => ToCore(c, model: true);

    public static Core.MatchConfig ToCore(MatchConfig c) => ToCore(c, model: false);

    static Core.MatchConfig ToCore(MatchConfig c, bool model)
    {
        var stats = c.Me.Concat(c.Opp).Select(ToStats).ToArray();
        var kickoff = c.Kickoff.Length == c.TeamSize ? c.Kickoff.Select(v => (v.X, v.Y)).ToArray() : null;
        return new Core.MatchConfig(c.TeamSize, stats, kickoff)
        {
            DropBallSteps = c.DropBallSteps,
            ObsDelay = c.ObsDelay,
            BallMaxSpeed = c.BallMaxSpeed,
            GoalArea = c.GoalArea,
            GoalAreaPush = c.GoalAreaPush,
            BurstSteps = c.BurstSteps,
            BurstCooldown = c.BurstCooldown,
            BurstAccel = c.BurstAccel,
            BurstMaxSpeed = c.BurstMaxSpeed,
            KickoffRadius = c.KickoffRadius,
            KickoffSteps = c.KickoffSteps,
            KickoffHalf = c.KickoffHalf,
            KickPowerNoise = model ? 0.0 : c.KickPowerNoise,
            KickRunNoise = model ? 0.0 : c.KickRunNoise,
            FieldHalfLength = c.FieldHalfLength,
            FieldHalfWidth = c.FieldHalfWidth,
            GoalHalfWidth = c.GoalHalfWidth,
        };
    }

    static Core.PlayerStats ToStats(PlayerConfig p) => new()
    {
        Radius = p.Radius,
        MaxSpeed = p.MaxSpeed,
        MaxAccel = p.MaxAccel,
        MaxKickPower = p.MaxKickPower,
        KickReach = p.KickReach,
        KickCooldown = p.KickCooldown,
        KickAccuracy = p.KickAccuracy,
        BallRestitution = p.BallRestitution,
        KickCarry = p.KickCarry,
        KickControlSpeed = p.KickControlSpeed,
        BallGrip = p.BallGrip,
        KickNoise = p.KickNoise,
    };

    /// <summary>
    /// Stav jádra z pozorování. Co zpráva nenese, zůstává nulové: generátor náhody, počítadlo míče rozhodčího,
    /// výbušnost soupeře a to, kdo měl úvodní výkop.
    /// </summary>
    public static Core.MatchState ToSim(GameState g)
    {
        var n = g.Me.Length;
        var s = default(Core.MatchState);
        s.PlayerCount = 2 * n;
        for (var i = 0; i < n; i++)
        {
            Body me = g.Me[i], opp = g.Opp[i];
            s.SetPlayer(i, me.Pos.X, me.Pos.Y, me.Vel.X, me.Vel.Y);
            s.SetPlayer(i + n, opp.Pos.X, opp.Pos.Y, opp.Vel.X, opp.Vel.Y);
            s.SetCooldown(i, me.Cooldown);
            s.SetCooldown(i + n, opp.Cooldown);
            s.SetBurst(i, me.Burst, me.BurstCooldown);
        }
        s.SetBall(g.Ball.Pos.X, g.Ball.Pos.Y, g.Ball.Vel.X, g.Ball.Vel.Y);
        if (g.KickoffLeft > 0)
        {
            s.KickoffLeft = g.KickoffLeft;
            s.KickoffTeam = g.KickoffMine == true ? 1 : 2;
        }
        s.ScoreL = g.ScoreMe;
        s.ScoreP = g.ScoreOpp;
        s.Step = g.Step;
        return s;
    }

    /// <summary>
    /// Pozorování ze stavu jádra, který už je v pohledu bota. Dává totéž co zpráva state po načtení
    /// (výbušnost soupeře se neposílá).
    /// </summary>
    public static GameState FromSim(in Core.MatchState view, int now)
    {
        var n = view.TeamSize;
        var g = new GameState
        {
            Step = view.Step,
            Now = now,
            Half = view.Half,
            StepsLeft = view.StepsLeft,
            ScoreMe = view.ScoreL,
            ScoreOpp = view.ScoreP,
            Me = new Body[n],
            Opp = new Body[n],
            Ball = new Body { Pos = new(view.BallX, view.BallY), Vel = new(view.BallVx, view.BallVy) },
        };
        for (var i = 0; i < n; i++)
        {
            g.Me[i] = new Body
            {
                Pos = new(view.X(i), view.Y(i)),
                Vel = new(view.Vx(i), view.Vy(i)),
                Cooldown = view.Cooldown(i),
                Burst = view.BurstLeftOf(i),
                BurstCooldown = view.BurstCooldownOf(i),
            };
            var p = i + n;
            g.Opp[i] = new Body
            {
                Pos = new(view.X(p), view.Y(p)),
                Vel = new(view.Vx(p), view.Vy(p)),
                Cooldown = view.Cooldown(p),
            };
        }
        if (view.KickoffLeft > 0)
        {
            g.KickoffMine = view.KickoffTeam == 1;
            g.KickoffLeft = view.KickoffLeft;
        }
        return g;
    }

    public static Core.PlayerAction ToCore(in PlayerAction a)
    {
        var c = new Core.PlayerAction(Finite(a.Accel.X), Finite(a.Accel.Y));
        if (a.Kick is { } k)
        {
            c.Kick = 1;
            c.Dx = Finite(k.Dir.X);
            c.Dy = Finite(k.Dir.Y);
            c.Power = Finite(k.Power);
        }
        if (a.Burst) c.Burst = 1;
        return c;
    }

    public static PlayerAction FromCore(in Core.PlayerAction a) => new()
    {
        Accel = new Vec(a.Ax, a.Ay),
        Kick = a.Kick != 0 ? new Kick { Dir = new Vec(a.Dx, a.Dy), Power = a.Power } : null,
        Burst = a.Burst != 0,
    };

    // Shodně se zápisem do zprávy (Wire.Num): nekonečna a NaN odejdou jako 0.
    static double Finite(double v) => double.IsFinite(v) ? v : 0;

    /// <summary>
    /// Zrychlení, které jádro hráči p v tomto kroku skutečně použije: požadavek oříznutý na největší zrychlení,
    /// při výbušnosti (běžící nebo právě spuštěné) na zrychlení výbušnosti.
    /// </summary>
    public static Vec AppliedAccel(in Core.MatchState s, Core.MatchConfig cfg, int p, in Core.PlayerAction a, out bool burstActive)
    {
        burstActive = false;
        if (cfg.BurstSteps > 0)
        {
            double v2 = s.Vx(p) * s.Vx(p) + s.Vy(p) * s.Vy(p);
            burstActive = s.BurstLeftOf(p) > 0 ||
                (a.Burst != 0 && s.BurstCooldownOf(p) == 0 && v2 < cfg.BurstMaxSpeed * cfg.BurstMaxSpeed);
        }
        double max = burstActive ? cfg.BurstAccel : cfg.Players[p].MaxAccel;
        return new Vec(a.Ax, a.Ay).Clamp(max);
    }
}
