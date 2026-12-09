using System.Text.Json;

namespace TamaBot;

/// <summary>Vektor ve 2D (souřadnice z pohledu bota: vlastní branka vlevo).</summary>
public readonly record struct Vec(double X, double Y)
{
    public static Vec operator +(Vec a, Vec b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec operator -(Vec a, Vec b) => new(a.X - b.X, a.Y - b.Y);
    public static Vec operator *(Vec a, double k) => new(a.X * k, a.Y * k);
    public static Vec operator *(double k, Vec a) => new(a.X * k, a.Y * k);
    public double Len => Math.Sqrt(X * X + Y * Y);
    public Vec Norm() { var l = Len; return l > 1e-12 ? new(X / l, Y / l) : new(0, 0); }
    public Vec Clamp(double max) { var l = Len; return l > max ? this * (max / l) : this; }
    public override string ToString() => FormattableString.Invariant($"({X:0.00}, {Y:0.00})");
}

public sealed class Body
{
    public Vec Pos;
    public Vec Vel;
    public int Cooldown;
    public int Burst;
    public int BurstCooldown;

    public static Body Parse(JsonElement e) => new()
    {
        Pos = new(e.GetProperty("x").GetDouble(), e.GetProperty("y").GetDouble()),
        Vel = new(e.GetProperty("vx").GetDouble(), e.GetProperty("vy").GetDouble()),
        Cooldown = e.TryGetProperty("cooldown", out var c) ? c.GetInt32() : 0,
        Burst = e.TryGetProperty("burst", out var b) ? b.GetInt32() : 0,
        BurstCooldown = e.TryGetProperty("burstCooldown", out var bc) ? bc.GetInt32() : 0,
    };
}

/// <summary>Vlastnosti jednoho hráče ze zprávy config. Výchozí hodnoty = pravidla 0.12.2.</summary>
public sealed class PlayerConfig
{
    public double Radius = 0.5;
    public double MaxSpeed = 6;
    public double MaxAccel = 15;
    public double MaxKickPower = 22;
    public double KickReach = 0.2;
    public int KickCooldown = 10;
    public double KickAccuracy = 0.85;
    public double BallRestitution = 0.1;
    public double KickCarry = 0;
    public double KickControlSpeed = 4;
    public double BallGrip = 1;
    public double KickNoise = 0.1;

    public static PlayerConfig Parse(JsonElement e)
    {
        var p = new PlayerConfig();
        if (e.TryGetProperty("radius", out var v)) p.Radius = v.GetDouble();
        if (e.TryGetProperty("maxSpeed", out v)) p.MaxSpeed = v.GetDouble();
        if (e.TryGetProperty("maxAccel", out v)) p.MaxAccel = v.GetDouble();
        if (e.TryGetProperty("maxKickPower", out v)) p.MaxKickPower = v.GetDouble();
        if (e.TryGetProperty("kickReach", out v)) p.KickReach = v.GetDouble();
        if (e.TryGetProperty("kickCooldown", out v)) p.KickCooldown = v.GetInt32();
        if (e.TryGetProperty("kickAccuracy", out v)) p.KickAccuracy = v.GetDouble();
        if (e.TryGetProperty("ballRestitution", out v)) p.BallRestitution = v.GetDouble();
        if (e.TryGetProperty("kickCarry", out v)) p.KickCarry = v.GetDouble();
        if (e.TryGetProperty("kickControlSpeed", out v)) p.KickControlSpeed = v.GetDouble();
        if (e.TryGetProperty("ballGrip", out v)) p.BallGrip = v.GetDouble();
        if (e.TryGetProperty("kickNoise", out v)) p.KickNoise = v.GetDouble();
        return p;
    }
}

/// <summary>Zpráva config. Výchozí hodnoty = pravidla 0.12.2 (server posílá všechna pole).</summary>
public sealed class MatchConfig
{
    /// <summary>Mělká kopie (např. pro obal n0:, který mozku zatají šum kopu 0.13).</summary>
    public MatchConfig Copy() => (MatchConfig)MemberwiseClone();
    public string MatchId = "";
    public string Rules = "";
    public string Opponent = "";
    public int StepLimitMs = 100;
    public int TeamSize = 3;
    public int ObsDelay = 3;
    public int DropBallSteps = 60;
    public double BallMaxSpeed = 24;
    public double BallRadius = 0.25;
    public double GoalArea = 4;
    public double GoalAreaPush = 0.5;
    public int BurstSteps = 10;
    public int BurstCooldown = 200;
    public double BurstAccel = 30;
    public double BurstMaxSpeed = 3;
    public double KickoffRadius = 3;
    public int KickoffSteps = 100;
    /// <summary>0.12.3: během výkopu oba týmy na vlastní polovině (tým s výkopem smí do kruhu). Server pole posílá jen, když platí.</summary>
    public bool KickoffHalf;
    /// <summary>0.13: šum síly kopu (0,1 = ±5 %). Chybí-li pole, je vypnutý.</summary>
    public double KickPowerNoise;
    /// <summary>0.13: šum směru podle rychlosti běhu (odchylka × (1 + KickRunNoise · |v|/vmax)). Chybí-li pole, je vypnutý.</summary>
    public double KickRunNoise;
    public PlayerConfig[] Me = [];
    public PlayerConfig[] Opp = [];
    public Vec[] Kickoff = [];
    /// <summary>Rozměry hřiště (0.13, od 27. 11.): polovina délky, polovina šířky, polovina branky. Ze zprávy config
    /// (fieldLength, fieldWidth, goalWidth); chybí-li, 40 × 20 s brankou 6.</summary>
    public double FieldHalfLength = 20.0, FieldHalfWidth = 10.0, GoalHalfWidth = 3.0;

    public static MatchConfig Parse(JsonElement e)
    {
        var c = new MatchConfig();
        if (e.TryGetProperty("matchId", out var v)) c.MatchId = v.GetString() ?? "";
        if (e.TryGetProperty("rules", out v)) c.Rules = v.GetString() ?? "";
        if (e.TryGetProperty("opponent", out v) && v.ValueKind == JsonValueKind.String) c.Opponent = v.GetString() ?? "";
        if (e.TryGetProperty("stepLimitMs", out v)) c.StepLimitMs = v.GetInt32();
        if (e.TryGetProperty("teamSize", out v)) c.TeamSize = v.GetInt32();
        if (e.TryGetProperty("obsDelay", out v)) c.ObsDelay = v.GetInt32();
        if (e.TryGetProperty("dropBallSteps", out v)) c.DropBallSteps = v.GetInt32();
        if (e.TryGetProperty("ballMaxSpeed", out v)) c.BallMaxSpeed = v.GetDouble();
        if (e.TryGetProperty("goalArea", out v)) c.GoalArea = v.GetDouble();
        if (e.TryGetProperty("goalAreaPush", out v)) c.GoalAreaPush = v.GetDouble();
        if (e.TryGetProperty("burstSteps", out v)) c.BurstSteps = v.GetInt32();
        if (e.TryGetProperty("burstCooldown", out v)) c.BurstCooldown = v.GetInt32();
        if (e.TryGetProperty("burstAccel", out v)) c.BurstAccel = v.GetDouble();
        if (e.TryGetProperty("burstMaxSpeed", out v)) c.BurstMaxSpeed = v.GetDouble();
        if (e.TryGetProperty("kickoffRadius", out v)) c.KickoffRadius = v.GetDouble();
        if (e.TryGetProperty("kickoffSteps", out v)) c.KickoffSteps = v.GetInt32();
        if (e.TryGetProperty("kickoffHalf", out v)) c.KickoffHalf = v.ValueKind == JsonValueKind.True;
        if (e.TryGetProperty("kickPowerNoise", out v)) c.KickPowerNoise = v.GetDouble();
        if (e.TryGetProperty("kickRunNoise", out v)) c.KickRunNoise = v.GetDouble();
        if (e.TryGetProperty("fieldLength", out v)) c.FieldHalfLength = v.GetDouble() / 2;
        if (e.TryGetProperty("fieldWidth", out v)) c.FieldHalfWidth = v.GetDouble() / 2;
        if (e.TryGetProperty("goalWidth", out v)) c.GoalHalfWidth = v.GetDouble() / 2;
        if (e.TryGetProperty("me", out v)) c.Me = v.EnumerateArray().Select(PlayerConfig.Parse).ToArray();
        if (e.TryGetProperty("opp", out v)) c.Opp = v.EnumerateArray().Select(PlayerConfig.Parse).ToArray();
        if (e.TryGetProperty("kickoff", out v))
            c.Kickoff = v.EnumerateArray().Select(p => new Vec(p[0].GetDouble(), p[1].GetDouble())).ToArray();
        if (c.Me.Length == 0) c.Me = Enumerable.Range(0, c.TeamSize).Select(_ => new PlayerConfig()).ToArray();
        if (c.Opp.Length == 0) c.Opp = Enumerable.Range(0, c.TeamSize).Select(_ => new PlayerConfig()).ToArray();
        return c;
    }
}

public sealed class GameState
{
    /// <summary>Krok, ze kterého pozorování je.</summary>
    public int Step;
    /// <summary>Krok, pro který se rozhoduje (Step + zpoždění pozorování).</summary>
    public int Now;
    public int Half;
    public int StepsLeft;
    public int ScoreMe;
    public int ScoreOpp;
    public Body[] Me = [];
    public Body[] Opp = [];
    public Body Ball = new();
    /// <summary>null = žádný výkop; true = výkop máme my; false = soupeř.</summary>
    public bool? KickoffMine;
    public int KickoffLeft;

    public static GameState Parse(JsonElement e)
    {
        var s = new GameState
        {
            Step = e.GetProperty("step").GetInt32(),
            Half = e.TryGetProperty("half", out var h) ? h.GetInt32() : 1,
            StepsLeft = e.TryGetProperty("stepsLeft", out var sl) ? sl.GetInt32() : 0,
            Me = e.GetProperty("me").EnumerateArray().Select(Body.Parse).ToArray(),
            Opp = e.GetProperty("opp").EnumerateArray().Select(Body.Parse).ToArray(),
            Ball = Body.Parse(e.GetProperty("ball")),
        };
        s.Now = e.TryGetProperty("now", out var n) ? n.GetInt32() : s.Step;
        if (e.TryGetProperty("score", out var sc))
        {
            s.ScoreMe = sc[0].GetInt32();
            s.ScoreOpp = sc[1].GetInt32();
        }
        if (e.TryGetProperty("kickoff", out var k) && k.ValueKind == JsonValueKind.Object)
        {
            s.KickoffMine = k.GetProperty("team").GetString() == "me";
            s.KickoffLeft = k.TryGetProperty("left", out var l) ? l.GetInt32() : 0;
        }
        return s;
    }
}

public struct Kick
{
    public Vec Dir;
    public double Power;
}

public struct PlayerAction
{
    public Vec Accel;
    public Kick? Kick;
    public bool Burst;
}

/// <summary>Rozhodovací logika jednoho týmu. Stejné rozhraní používá živý bot i lokální aréna.</summary>
public interface IBrain
{
    /// <summary>Začátek zápasu. Seed řídí veškerou náhodu mozku, aby šlo rozhodování přehrát ze záznamu.</summary>
    void StartMatch(MatchConfig cfg, ulong seed);

    /// <summary>Akce všech vlastních hráčů pro krok s.Now.</summary>
    PlayerAction[] Decide(GameState s);
}
