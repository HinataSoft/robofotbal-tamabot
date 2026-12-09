namespace TamaBot;

/// <summary>Laditelné parametry týmového mozku. Výchozí hodnoty = v3 z HinataBota; V2 a V1 jsou starší verze, V3b zdatnější sparingpartner.</summary>
public sealed class TeamParams
{
    /// <summary>Jak daleko za míčem (proti směru hry) hráč míč přebírá.</summary>
    public double BehindBall = 0.62;
    /// <summary>Poloměr oblouku brankáře kolem středu vlastní branky.</summary>
    public double KeeperRadius = 2.2;
    /// <summary>O kolik kroků dřív musí být jiný hráč u míče, aby převzal roli (brání přepínání tam a zpět).</summary>
    public int RoleHysteresis = 3;
    /// <summary>Odstup podpůrného hráče za míčem, když bráníme.</summary>
    public double SupportBack = 7;
    /// <summary>Rezerva soupeře při odhadu, zda stihne zachytit náš kop (m).</summary>
    public double InterceptMargin = 0.35;
    /// <summary>Kolik kroků dráhy kopu se hodnotí.</summary>
    public int KickHorizon = 45;

    // --- dovednosti v2 ---
    public bool Burst = true, Dribble = true, Pass = true;
    /// <summary>Výbušnost při závodu o míč: použít, když se časy k míči liší nejvýš o tolik kroků.</summary>
    public int BurstRace = 4;
    /// <summary>Vést míč jen tehdy, když se k němu soupeř nedostane dřív než za tolik kroků…</summary>
    public int PressureSteps = 6;
    /// <summary>…a žádný soupeř není blíž než tolik metrů.</summary>
    public double PressureDist = 2.2;
    /// <summary>O kolik je držení míče při vedení cennější než míč bez pána na stejném místě.</summary>
    public double DribbleBonus = 14;
    /// <summary>O kolik je cennější míč u spoluhráče.</summary>
    public double PassBonus = 3;
    /// <summary>Trest za míč, ke kterému se dřív dostane soupeř.</summary>
    public double LossPenalty = 8;
    /// <summary>Slabší síla kopu pro přihrávky (vedle plné).</summary>
    public double SoftKick = 13;
    /// <summary>O kolik kroků dřív než míč musí být spoluhráč na místě, aby se kop počítal za přihrávku.</summary>
    public int ReceiveSlack = 2;
    /// <summary>O kolik metrů blíž musíme být k místu, kde se volný míč zastaví, aby se počítal za náš.</summary>
    public double FreeBallEdge = 0.5;
    /// <summary>Rezerva soupeře při hodnocení střely na branku (menší = střílí se častěji).</summary>
    public double ShotMargin = 0.1;
    /// <summary>Když by každý kop skončil u soupeře, míč radši držet a vést pryč (pokud soupeř není těsně u něj).</summary>
    public bool ShieldWhenLost = false;
    /// <summary>Jak blízko smí být soupeř, aby se míč ještě dal držet místo ztraceného kopu.</summary>
    public double ShieldDist = 1.3;

    // --- opravy z rozboru chyb (v HinataBotovi z v5; ve v3 vypnuté, zapíná je v3b) ---
    /// <summary>Dojíždění na místo bez kmitání kolem cíle.</summary>
    public bool SmoothArrive = false;
    /// <summary>Stálý brankář: k míči vyráží jen u vlastní branky, jinak drží místo.</summary>
    public bool HomeKeeper = false;
    /// <summary>Jak blízko vlastní brance musí být místo převzetí míče, aby k němu vyrazil brankář.</summary>
    public double KeeperRange = 9;
    /// <summary>Výměna brankáře: jiný hráč mimo míč je brance blíž aspoň o tolik metrů (0 = vypnuto).</summary>
    public double KeeperSwap = 0;
    /// <summary>Letí-li míč k hráči, nejdřív se mu postavit do dráhy.</summary>
    public bool Receive = false;
    /// <summary>Příjem míče i pro hráče, který zrovna nemá roli „u míče“ (příjemce přihrávky).</summary>
    public bool ReceiveAll = false;
    /// <summary>Brankář nevybíhá proti přihrávkám: mimo střelu na branku zasahuje jen do KeeperReach metrů od branky.</summary>
    /// <summary>O sporný míč nejkratší cestou: když se k němu soupeř dostane nejvýš o ContestMargin kroků později
    /// než my, jít rovnou do dráhy míče a zastavit ho tělem, ne obíhat na místo za míčem.</summary>
    public bool FirstTouch = false;
    public int ContestMargin = 6;
    public bool KeeperStay = false;
    public double KeeperReach = 4;
    /// <summary>Brankář jde k míči jen tehdy, když u něj bude aspoň o tolik kroků dřív než soupeř (−1 = nehlídat).</summary>
    public int KeeperLead = -1;

    // --- empirická obrana (v3b) ---
    /// <summary>Když bráníme, třetí hráč se staví do střelecké dráhy mezi míč a vlastní branku.</summary>
    public bool BlockLane = false;
    /// <summary>Jak daleko od míče stojí (podíl vzdálenosti míč–branka, v mezích BlockMin až BlockMax metrů).</summary>
    public double BlockShare = 0.45, BlockMin = 2.5, BlockMax = 6;

    /// <summary>Vzadu nehazardovat: brankář míč nevede; na vlastní třetině (x pod SafeZoneX) jen s náskokem SafeSteps kroků.</summary>
    public bool SafeBack = false;
    public double SafeZoneX = -7;
    public int SafeSteps = 14;

    /// <summary>v1: bez přihrávek, vedení míče a výbušnosti.</summary>
    public static TeamParams V1 { get { var p = new TeamParams(); p.Burst = false; p.Dribble = false; p.Pass = false; p.DribbleBonus = 5; p.ShotMargin = 0.35; return p; } }
    /// <summary>v2: první verze s přihrávkami, vedením míče a výbušností (míč vedla málo, střílela opatrně).</summary>
    public static TeamParams V2 { get { var p = new TeamParams(); p.DribbleBonus = 5; p.ShotMargin = 0.35; return p; } }
    /// <summary>v3: doladěné vedení míče a střelba, rozhodování pravidly (výchozí hodnoty parametrů).</summary>
    public static TeamParams V3 => new();
    /// <summary>v3b: pravidla bez hledání, s opravami z rozboru chyb a empirickou obranou; zdatnější sparingpartner.</summary>
    public static TeamParams V3b => new() { SmoothArrive = true, HomeKeeper = true, Receive = true, FirstTouch = true, KeeperStay = true, SafeBack = true };
}

/// <summary>
/// Týmový mozek: stav v kroku rozhodnutí, role podle času k míči, převzetí míče zezadu, brankář na spojnici míče
/// a branky. S míčem volí mezi střelou, přihrávkou, vedením míče a odkopem podle toho, kde míč skončí a u koho.
/// </summary>
public sealed class TeamBrain(TeamParams? prm = null) : IBrain
{
    const double Dt = 0.0125, Step = 0.05;
    const int Substeps = 4;
    const double HalfW = 20, HalfH = 10;
    static readonly Vec OwnGoal = new(-HalfW, 0), OppGoal = new(HalfW, 0);

    readonly TeamParams _p = prm ?? new TeamParams();
    MatchConfig _cfg = new();
    SimWorld _sim = null!;
    PlayerAction[]?[] _sent = [];
    double[] _sprint = [];
    int _chaser = -1, _keeper = -1, _home = -1;
    Vec _supportTarget;
    bool _hasSupportTarget;

    bool V2 => _p.Burst || _p.Dribble || _p.Pass;

    /// <summary>Počítadla toho, co mozek dělal (pro měření v nástrojích; na hru nemají vliv).</summary>
    public sealed class Usage
    {
        public long Steps, WithBall, DribbleSteps, Kicks, Shots, Passes, FreeKicks, LostKicks, BurstChaser, BurstKeeper;
    }
    public Usage Used { get; } = new();
    int _kind;   // druh naposledy hodnoceného kopu: 1 střela, 2 přihrávka, 3 volný míč pro nás, 4 míč pro soupeře

    public void StartMatch(MatchConfig cfg, ulong seed)
    {
        _cfg = cfg;
        _sim = new SimWorld(cfg);
        _sent = new PlayerAction[]?[2500];
        _chaser = -1;
        _keeper = -1;
        _home = -1;
        _hasSupportTarget = false;
        // dráha z klidu při zrychlení naplno po k krocích: horní odhad, kam se hráč za k kroků dostane
        var pc = cfg.Opp.Length > 0 ? cfg.Opp[0] : new PlayerConfig();
        _sprint = new double[128];
        double x = 0, v = 0;
        for (int k = 1; k < _sprint.Length; k++)
        {
            for (int s = 0; s < Substeps; s++) { v = Math.Min(pc.MaxSpeed, v + pc.MaxAccel * Dt); x += v * Dt; }
            _sprint[k] = x;
        }
    }

    public PlayerAction[] Decide(GameState obs)
    {
        int n = obs.Me.Length;
        var s = _sim.Predict(obs, step => step >= 0 && step < _sent.Length ? _sent[step] : null);
        var actions = new PlayerAction[n];
        var ball = _sim.Roll(s.Ball.Pos, s.Ball.Vel, 70);
        Used.Steps++;

        // --- role podle času k míči ---
        var eta = new int[n];
        var meet = new int[n];
        for (int i = 0; i < n; i++) eta[i] = Intercept(s.Me[i], _cfg.Me[i], ball, out meet[i]);
        int oppEta = V2 ? OppEta(s, ball) : 0;
        if (_p.HomeKeeper && n >= 2)
        {
            // stálý brankář: na začátku ten nejblíž brance; k míči jde jen tehdy, když ho převezme u vlastní branky
            // a je tam zřetelně dřív než hráči z pole
            if (_home < 0 || _home >= n)
            {
                _home = 0;
                for (int i = 1; i < n; i++)
                    if ((s.Me[i].Pos - OwnGoal).Len < (s.Me[_home].Pos - OwnGoal).Len) _home = i;
            }
            // výměna rolí: je-li brankář daleko od branky a jiný hráč, který právě nejde k míči, je jí o dost blíž,
            // stane se brankářem on (původní brankář se nemusí vracet přes celé hřiště)
            if (_p.KeeperSwap > 0)
            {
                double homeDist = (s.Me[_home].Pos - OwnGoal).Len;
                for (int i = 0; i < n; i++)
                    if (i != _home && i != _chaser && homeDist > _p.KeeperRange * 0.6 && (s.Me[i].Pos - OwnGoal).Len + _p.KeeperSwap < homeDist)
                    {
                        _home = i;
                        homeDist = (s.Me[i].Pos - OwnGoal).Len;
                    }
            }
            int field = -1;
            for (int i = 0; i < n; i++)
                if (i != _home && (field < 0 || eta[i] < eta[field])) field = i;
            bool keeperGoes = eta[_home] + 2 < eta[field] && (ball.At(meet[_home]) - OwnGoal).Len < _p.KeeperRange;
            // brankář opouští branku jen k míči, u kterého bude dřív než soupeř; jinak kryje střelu
            if (_p.KeeperLead >= 0 && eta[_home] + _p.KeeperLead > oppEta) keeperGoes = false;
            if (keeperGoes) _chaser = _home;
            else if (_chaser < 0 || _chaser >= n || _chaser == _home || eta[field] + _p.RoleHysteresis < eta[_chaser]) _chaser = field;
            _keeper = _home;
            if (_chaser == _home)
            {
                // brankář šel k míči: branku zatím hlídá ten ze zbylých, kdo je jí nejblíž
                _keeper = -1;
                for (int i = 0; i < n; i++)
                    if (i != _home && (_keeper < 0 || (s.Me[i].Pos - OwnGoal).Len < (s.Me[_keeper].Pos - OwnGoal).Len)) _keeper = i;
            }
        }
        else
        {
            int best = 0;
            for (int i = 1; i < n; i++) if (eta[i] < eta[best]) best = i;
            if (_chaser < 0 || _chaser >= n || eta[best] + _p.RoleHysteresis < eta[_chaser]) _chaser = best;

            int keeper = -1;
            double keeperDist = double.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (i == _chaser) continue;
                double d = (s.Me[i].Pos - OwnGoal).Len - (i == _keeper ? 1.5 : 0);
                if (d < keeperDist) { keeperDist = d; keeper = i; }
            }
            _keeper = keeper;
        }

        bool attacking = V2 && eta[_chaser] <= oppEta + 2;

        for (int i = 0; i < n; i++)
        {
            var me = s.Me[i];
            var pc = _cfg.Me[i];
            Vec accel;
            bool burst = false;
            if (i == _chaser)
            {
                Vec? aim = null;
                Vec? steer = Receiving(me, pc, s, ball) ?? Contest(me, pc, s, ball, oppEta);
                if (steer != null) { }
                else if (me.Cooldown == 0 && HasBall(me, pc, s))
                {
                    bool found = BestKick(me, pc, s, i, out var kick, out double kickScore);
                    bool dribble = _p.Dribble && kickScore < 500 && CanDribble(me, s, oppEta);
                    if (_p.Dribble && _p.ShieldWhenLost && !dribble && _kind == 4 && NearestOpp(s) > _p.ShieldDist) { dribble = true; kickScore = double.NegativeInfinity; }
                    Used.WithBall++;
                    if (dribble && kickScore <= Value(s.Ball.Pos) + _p.DribbleBonus) { aim = DribbleDir(me, s); Used.DribbleSteps++; }
                    else if (found) { actions[i].Kick = kick; CountKick(); }
                }
                accel = steer ?? Chase(me, pc, s, ball, meet[i], aim);
                if (_p.Burst && Math.Abs(eta[i] - oppEta) <= _p.BurstRace && (TakePoint(ball.At(meet[i]), null) - me.Pos).Len > 2.5)
                    burst = true;
            }
            else if (i == _keeper)
            {
                accel = Keep(me, pc, s, ball, out bool urgent);
                burst = _p.Burst && urgent;
                if (me.Cooldown == 0 && HasBall(me, pc, s) && BestKick(me, pc, s, i, out var kick, out _)) { actions[i].Kick = kick; CountKick(); }
            }
            else
            {
                // letí-li míč k tomuto hráči, jde mu do dráhy, i když zatím není „hráč u míče“
                accel = (_p.ReceiveAll ? Receiving(me, pc, s, ball) : null)
                    ?? (attacking && _p.Pass ? SupportForward(me, pc, s)
                    : _p.BlockLane ? Block(me, pc, s) : Support(me, pc, s, i));
                if (me.Cooldown == 0 && HasBall(me, pc, s) && BestKick(me, pc, s, i, out var kick, out _)) { actions[i].Kick = kick; CountKick(); }
            }

            // výbušnost: spustit jde jen z malé rychlosti; dokud běží, platí vyšší strop zrychlení
            bool start = burst && me.Burst == 0 && me.BurstCooldown == 0 && me.Vel.Len < _cfg.BurstMaxSpeed - 0.1 && _cfg.BurstSteps > 0;
            if (start) { actions[i].Burst = true; if (i == _chaser) Used.BurstChaser++; else Used.BurstKeeper++; }
            if ((start || me.Burst > 0) && accel.Len >= pc.MaxAccel - 1e-6) accel = accel.Norm() * _cfg.BurstAccel;
            actions[i].Accel = accel;
        }

        if (obs.Now >= 0 && obs.Now < _sent.Length) _sent[obs.Now] = actions;
        return actions;
    }

    // ---------- pohyb ----------

    /// <summary>
    /// Kdy hráč nejdřív stihne místo převzetí míče (kousek za míčem směrem od soupeřovy branky).
    /// Vrací počet kroků a index bodu dráhy míče, kde k tomu dojde.
    /// </summary>
    int Intercept(Body me, PlayerConfig pc, BallPath ball, out int meet)
    {
        int last = ball.Steps;
        for (int k = 0; k <= last; k++)
        {
            var target = TakePoint(ball.Pos[k], null);
            double dist = (target - me.Pos).Len;
            // rychlé vyloučení: ani plnou rychlostí tam za k kroků nedojede
            if (dist - 0.3 > pc.MaxSpeed * Step * k + 0.5) continue;
            if (StepsToReach(me, pc, target, 0.3, k) <= k) { meet = k; return k; }
        }
        meet = last;
        return last + StepsToReach(me, pc, TakePoint(ball.Pos[last], null), 0.3, 200);
    }

    /// <summary>Za kolik kroků se k míči dostane nejrychlejší soupeř (dotyk tělem).</summary>
    int OppEta(GameState s, BallPath ball)
    {
        int bestEta = ball.Steps + 50;
        for (int j = 0; j < s.Opp.Length; j++)
        {
            var o = s.Opp[j];
            var pc = _cfg.Opp[j];
            for (int k = 0; k <= ball.Steps && k < bestEta; k++)
            {
                double dist = (ball.Pos[k] - o.Pos).Len;
                if (dist - 0.8 > pc.MaxSpeed * Step * k + 0.5) continue;
                if (StepsToReach(o, pc, ball.Pos[k], 0.8, k) <= k) { bestEta = k; break; }
            }
        }
        return bestEta;
    }

    /// <summary>Místo převzetí: kousek za míčem proti směru hry (dir; bez něj směr na soupeřovu branku).</summary>
    Vec TakePoint(Vec ball, Vec? dir)
    {
        var g = dir ?? (OppGoal - ball).Norm();
        var t = ball - g * _p.BehindBall;
        return new Vec(Math.Clamp(t.X, -19.5, 19.5), Math.Clamp(t.Y, -9.5, 9.5));
    }

    /// <summary>Počet kroků, než hráč řízený na průjezd dorazí do vzdálenosti radius od cíle (nejvýš limit + 1).</summary>
    static int StepsToReach(Body me, PlayerConfig pc, Vec target, double radius, int limit)
    {
        double x = me.Pos.X, y = me.Pos.Y, vx = me.Vel.X, vy = me.Vel.Y;
        double r2 = radius * radius, max2 = pc.MaxSpeed * pc.MaxSpeed;
        for (int k = 0; k <= limit; k++)
        {
            double dx = target.X - x, dy = target.Y - y, d2 = dx * dx + dy * dy;
            if (d2 <= r2) return k;
            double d = Math.Sqrt(d2);
            // zrychlení naplno ve směru (rychlost k cíli − současná rychlost)
            double ax = (dx / d * pc.MaxSpeed - vx) / Step, ay = (dy / d * pc.MaxSpeed - vy) / Step;
            double a2 = ax * ax + ay * ay;
            if (a2 > pc.MaxAccel * pc.MaxAccel) { double f = pc.MaxAccel / Math.Sqrt(a2); ax *= f; ay *= f; }
            for (int sub = 0; sub < Substeps; sub++)
            {
                vx += ax * Dt; vy += ay * Dt;
                double m2 = vx * vx + vy * vy;
                if (m2 > max2) { double f = pc.MaxSpeed / Math.Sqrt(m2); vx *= f; vy *= f; }
                x += vx * Dt; y += vy * Dt;
            }
        }
        return limit + 1;
    }

    /// <summary>Zrychlení k průjezdu bodem plnou rychlostí.</summary>
    static Vec Through(Body me, PlayerConfig pc, Vec target) =>
        (((target - me.Pos).Norm() * pc.MaxSpeed - me.Vel) * (1 / Step)).Clamp(pc.MaxAccel);

    /// <summary>Zrychlení k dojetí do bodu se zastavením.</summary>
    Vec Arrive(Body me, PlayerConfig pc, Vec target)
    {
        var d = target - me.Pos;
        double dist = d.Len;
        double speed = Math.Min(pc.MaxSpeed, Math.Sqrt(2 * pc.MaxAccel * 0.8 * dist));
        // těsně u cíle nepřestřelit: za jeden krok nejvýš polovinu zbývající vzdálenosti
        if (_p.SmoothArrive) speed = Math.Min(speed, dist / Step * 0.5);
        return ((d.Norm() * speed - me.Vel) * (1 / Step)).Clamp(pc.MaxAccel);
    }

    /// <summary>Cesta k míči a jeho postrkování. aim = směr, kterým míč vést (bez něj na soupeřovu branku).</summary>
    Vec Chase(Body me, PlayerConfig pc, GameState s, BallPath ball, int meet, Vec? aim)
    {
        var b = s.Ball.Pos;
        var g = aim ?? (OppGoal - b).Norm();
        var toBall = b - me.Pos;
        double dist = toBall.Len;
        double behind = dist > 1e-9 ? (toBall.X * g.X + toBall.Y * g.Y) / dist : 1;

        // u míče a za ním: projet míčem ve směru hry (tělo ho postrčí, kop přijde hned, jak to půjde)
        if (dist < 1.4 && behind > 0.6)
            return (((g * pc.MaxSpeed) - me.Vel) * (1 / Step)).Clamp(pc.MaxAccel);

        var bk = ball.At(meet);
        var gk = aim ?? (OppGoal - bk).Norm();
        var rel = bk - me.Pos;
        double relLen = rel.Len;
        double behindK = relLen > 1e-9 ? (rel.X * gk.X + rel.Y * gk.Y) / relLen : 1;
        // hráč je před míčem: objet ho bokem, jinak by ho postrčil k vlastní brance
        if (behindK < 0.15 && relLen < 4)
        {
            var perp = new Vec(-gk.Y, gk.X);
            var off = me.Pos - bk;
            double side = off.X * perp.X + off.Y * perp.Y >= 0 ? 1 : -1;
            // u mantinelu objíždět stranou do hřiště
            if (Math.Abs(bk.Y + perp.Y * side * 1.3) > HalfH - 0.6) side = -side;
            return Through(me, pc, bk + perp * (side * 1.3) - gk * 0.4);
        }
        return Through(me, pc, TakePoint(bk, aim));
    }

    /// <summary>
    /// Míč letí rychle k hráči: postavit se mu do dráhy v nejbližším bodě, kam hráč dojede s předstihem, a počkat.
    /// Tělo míč zastaví a pak se hraje dál. Vrací null, když míč k hráči neletí nebo ho nestihne.
    /// </summary>
    Vec? Receiving(Body me, PlayerConfig pc, GameState s, BallPath ball)
    {
        if (!_p.Receive) return null;
        var rel = me.Pos - s.Ball.Pos;
        double dist = rel.Len;
        if (dist < 1.2 || s.Ball.Vel.Len < 6) return null;
        if ((s.Ball.Vel.X * rel.X + s.Ball.Vel.Y * rel.Y) / dist < 4) return null;
        for (int k = 1; k <= ball.Steps; k++)
        {
            var q = ball.Pos[k];
            if ((q - me.Pos).Len - 0.35 > pc.MaxSpeed * Step * k) continue;
            if (StepsToReach(me, pc, q, 0.35, k) <= k - 1) return Arrive(me, pc, q);
        }
        return null;
    }

    /// <summary>
    /// Sporný míč: soupeř je u něj skoro stejně rychle jako my. Jít nejkratší cestou do dráhy míče (první bod,
    /// kde se ho stihneme dotknout). Vrací null, když míč sporný není nebo ho už máme.
    /// </summary>
    Vec? Contest(Body me, PlayerConfig pc, GameState s, BallPath ball, int oppEta)
    {
        if (!_p.FirstTouch || HasBall(me, pc, s)) return null;
        double touch = pc.Radius + _cfg.BallRadius;
        for (int k = 0; k <= ball.Steps; k++)
        {
            var q = ball.Pos[k];
            if ((q - me.Pos).Len - touch > pc.MaxSpeed * Step * k + 0.5) continue;
            if (StepsToReach(me, pc, q, touch, k) > k) continue;
            if (oppEta > k + _p.ContestMargin) return null;   // máme dost času převzít míč pořádně
            return Through(me, pc, q);
        }
        return null;
    }

    Vec Keep(Body me, PlayerConfig pc, GameState s, BallPath ball, out bool urgent)
    {
        urgent = false;
        bool shot = ball.GoalStep >= 0 && !ball.GoalForUs;
        int bestSlack = -1;
        Vec bestPoint = default;
        // míč míří k naší brance: postavit se mu do dráhy v nejbližším bodě, kam brankář stihne dojet
        for (int k = 1; k <= ball.Steps; k++)
        {
            var q = ball.Pos[k];
            if (q.X > -13) continue;
            bool threat = ball.GoalStep >= 0 && !ball.GoalForUs || Math.Abs(q.Y) < 4.5;
            if (!threat) continue;
            // přihrávka před brankou není důvod vybíhat: mimo střelu jen do KeeperReach metrů od branky
            if (_p.KeeperStay && !shot && (q - OwnGoal).Len > _p.KeeperReach) continue;
            int need = StepsToReach(me, pc, q, 0.45, k);
            if (need <= k)
            {
                if (!_p.KeeperStay)
                {
                    // těsně: pomůže výbušnost
                    urgent = k - need <= 1 && (q - me.Pos).Len > 1.0;
                    return Arrive(me, pc, q);
                }
                // z dosažitelných bodů vzít ten s největší časovou rezervou (bývá blíž brance)
                if (k - need > bestSlack) { bestSlack = k - need; bestPoint = q; }
            }
        }
        if (bestSlack >= 0)
        {
            urgent = bestSlack <= 1 && (bestPoint - me.Pos).Len > 1.0;
            return Arrive(me, pc, bestPoint);
        }
        if (ball.GoalStep >= 0 && !ball.GoalForUs)
        {
            // nestíhá nikde: aspoň co nejrychleji k místu, kudy míč projde těsně před brankou
            urgent = true;
            return Through(me, pc, ball.Pos[Math.Max(0, ball.GoalStep - 1)]);
        }
        var dir = (s.Ball.Pos - OwnGoal).Norm();
        if (dir.X < 0.15) dir = new Vec(0.15, dir.Y).Norm();
        var home = OwnGoal + dir * _p.KeeperRadius;
        return Arrive(me, pc, new Vec(Math.Max(home.X, -19.4), home.Y));
    }

    Vec Support(Body me, PlayerConfig pc, GameState s, int index)
    {
        _hasSupportTarget = false;
        var b = s.Ball.Pos;
        double y = Math.Abs(b.Y) > 2 ? -Math.Sign(b.Y) * 3.5 : (index % 2 == 0 ? 4 : -4);
        var target = new Vec(Math.Clamp(b.X - _p.SupportBack, -13, 12), y);
        // při soupeřově výkopu ven ze středového kruhu
        if (s.KickoffMine == false && target.Len < _cfg.KickoffRadius + 1) target = new Vec(-(_cfg.KickoffRadius + 1), y);
        return Arrive(me, pc, target);
    }

    /// <summary>
    /// Když bráníme: postavit se do střelecké dráhy mezi míč a střed vlastní branky, blíž k míči než brankář.
    /// Tělo v dráze zastaví střelu ze střední vzdálenosti a zúží úhel.
    /// </summary>
    Vec Block(Body me, PlayerConfig pc, GameState s)
    {
        _hasSupportTarget = false;
        var b = s.Ball.Pos;
        var toGoal = OwnGoal - b;
        double len = toGoal.Len;
        double d = Math.Clamp(len * _p.BlockShare, _p.BlockMin, _p.BlockMax);
        // u vlastní branky nelézt brankáři do cesty: zůstat aspoň kus před ním
        d = Math.Min(d, Math.Max(0.5, len - _p.KeeperRadius - 1.2));
        var target = b + toGoal.Norm() * d;
        target = new Vec(Math.Clamp(target.X, -19.4, 19.4), Math.Clamp(target.Y, -9.4, 9.4));
        // při soupeřově výkopu ven ze středového kruhu
        if (s.KickoffMine == false && target.Len < _cfg.KickoffRadius + 1) target = new Vec(-(_cfg.KickoffRadius + 1), target.Y);
        return Arrive(me, pc, target);
    }

    /// <summary>
    /// Když máme míč: nabídnout se před míčem ve volném prostoru s volnou přihrávkovou dráhou.
    /// Cíl se mění, jen když je nový zřetelně lepší, ať hráč nekmitá.
    /// </summary>
    Vec SupportForward(Body me, PlayerConfig pc, GameState s)
    {
        var b = s.Ball.Pos;
        Vec best = default;
        double bestScore = double.NegativeInfinity, keepScore = double.NegativeInfinity;
        for (int ix = 0; ix < 4; ix++)
            for (int iy = 0; iy < 5; iy++)
            {
                var c = new Vec(Math.Min(b.X + 3 + 4 * ix, 16), -7 + 3.5 * iy);
                double score = Offer(c, b, s);
                if (score > bestScore) { bestScore = score; best = c; }
            }
        if (_hasSupportTarget) keepScore = Offer(_supportTarget, b, s) + 1.5;
        if (!_hasSupportTarget || bestScore > keepScore) { _supportTarget = best; _hasSupportTarget = true; }
        return Arrive(me, pc, _supportTarget);
    }

    double Offer(Vec c, Vec ball, GameState s)
    {
        double open = double.MaxValue, lane = double.MaxValue;
        foreach (var o in s.Opp)
        {
            open = Math.Min(open, (o.Pos - c).Len);
            lane = Math.Min(lane, SegmentDistance(o.Pos, ball, c));
        }
        double dist = (c - ball).Len;
        return 0.5 * Value(c) + Math.Min(open, 5) + (lane > 1.6 ? 3 : 0) - 0.25 * Math.Abs(dist - 9) - (c.X < ball.X ? 3 : 0);
    }

    static double SegmentDistance(Vec p, Vec a, Vec b)
    {
        var ab = b - a;
        double len2 = ab.X * ab.X + ab.Y * ab.Y;
        double t = len2 > 1e-12 ? Math.Clamp(((p.X - a.X) * ab.X + (p.Y - a.Y) * ab.Y) / len2, 0, 1) : 0;
        return (a + ab * t - p).Len;
    }

    // ---------- s míčem ----------

    /// <summary>Hodnota místa, kde míč je: čím blíž soupeřově brance, tím lépe.</summary>
    static double Value(Vec q) => -(OppGoal - q).Len;

    /// <summary>Míč je v dosahu kopu a dost pomalý, aby šel kopnout.</summary>
    bool HasBall(Body me, PlayerConfig pc, GameState s)
    {
        double dist = (s.Ball.Pos - me.Pos).Len;
        double reach = pc.Radius + _cfg.BallRadius + pc.KickReach;
        return dist <= reach + 0.03 && dist > 1e-9 && (s.Ball.Vel - me.Vel).Len <= pc.KickControlSpeed + 0.5;
    }

    /// <summary>Míč lze vést: soupeř se k němu hned tak nedostane a nikdo není nablízku.</summary>
    bool CanDribble(Body me, GameState s, int oppEta)
    {
        // vzadu nehazardovat: na vlastní třetině vést míč jen s velkým náskokem, brankář ho nevede nikdy
        if (_p.SafeBack)
        {
            if (_chaser == _home && _p.HomeKeeper) return false;
            if (s.Ball.Pos.X < _p.SafeZoneX && oppEta < _p.SafeSteps) return false;
        }
        if (oppEta < _p.PressureSteps) return false;
        foreach (var o in s.Opp)
            if ((o.Pos - s.Ball.Pos).Len < _p.PressureDist) return false;
        return true;
    }

    double NearestOpp(GameState s)
    {
        double d = double.MaxValue;
        foreach (var o in s.Opp) d = Math.Min(d, (o.Pos - s.Ball.Pos).Len);
        return d;
    }

    /// <summary>Směr vedení míče: k brance, ale stranou od soupeřů a mantinelů; bez prudkých změn.</summary>
    Vec DribbleDir(Body me, GameState s)
    {
        var b = s.Ball.Pos;
        double baseAng = Math.Atan2(OppGoal.Y - b.Y, OppGoal.X - b.X);
        double curAng = me.Vel.Len > 1 ? Math.Atan2(me.Vel.Y, me.Vel.X) : baseAng;
        Vec best = (OppGoal - b).Norm();
        double bestScore = double.NegativeInfinity;
        for (int c = -5; c <= 5; c++)
        {
            double ang = baseAng + c * 15 * Math.PI / 180;
            var d = new Vec(Math.Cos(ang), Math.Sin(ang));
            var ahead = b + d * 4;
            if (Math.Abs(ahead.X) > HalfW - 1 || Math.Abs(ahead.Y) > HalfH - 1) continue;
            double clear = double.MaxValue;
            foreach (var o in s.Opp) clear = Math.Min(clear, SegmentDistance(o.Pos, b, ahead));
            double turn = Math.Abs(Math.IEEERemainder(ang - curAng, 2 * Math.PI));
            double score = Value(ahead) + 0.9 * Math.Min(clear, 4) - 0.6 * turn;
            if (score > bestScore) { bestScore = score; best = d; }
        }
        return best;
    }

    /// <summary>
    /// Nejlepší kop z vějíře směrů (a u v2 i sil): gól dřív, než ho soupeř stihne zachytit; jinak podle toho,
    /// kde a u koho míč skončí. Vrací false, když žádný směr nejde (tělo stojí míči v cestě).
    /// </summary>
    bool BestKick(Body me, PlayerConfig pc, GameState s, int self, out Kick kick, out double bestScore)
    {
        kick = default;
        bestScore = double.NegativeInfinity;
        var toBall = s.Ball.Pos - me.Pos;
        double dist = toBall.Len;
        if (dist < 1e-9) return false;
        var outward = toBall * (1 / dist);
        bool found = false;
        int bestKind = 0;
        int candidates = _p.Pass ? 26 + 19 : 26;
        for (int c = 0; c < candidates; c++)
        {
            Vec dir;
            double power = pc.MaxKickPower;
            if (c < 7) dir = (new Vec(HalfW, -2.4 + 0.8 * c) - s.Ball.Pos).Norm();          // do branky
            else
            {
                int f = c < 26 ? c - 7 : c - 26;                                             // vějíř dopředu, plnou a slabší silou
                if (c >= 26) power = Math.Min(_p.SoftKick, pc.MaxKickPower);
                double ang = (-90 + 10 * f) * Math.PI / 180;
                dir = new Vec(Math.Cos(ang), Math.Sin(ang));
            }
            // tělo nesmí stát míči v cestě
            if (dir.X * outward.X + dir.Y * outward.Y < 0.12) continue;
            var cmd = _sim.Aim(me.Vel, dir, power, pc, out var w);
            var path = _sim.Roll(s.Ball.Pos, w, _p.KickHorizon);
            double score = _p.Pass ? ScoreKickV2(path, s, self) : ScoreKick(path, s);
            if (score > bestScore) { bestScore = score; kick = cmd; found = true; bestKind = _kind; }
        }
        _kind = bestKind;
        return found;
    }

    void CountKick()
    {
        Used.Kicks++;
        switch (_kind)
        {
            case 1: Used.Shots++; break;
            case 2: Used.Passes++; break;
            case 3: Used.FreeKicks++; break;
            default: Used.LostKicks++; break;
        }
    }

    /// <summary>První krok dráhy, ve kterém se k míči stihne dostat soupeř (−1 = nestihne).</summary>
    int CaughtAt(BallPath path, GameState s, int end) => CaughtAt(path, s, end, _p.InterceptMargin);

    int CaughtAt(BallPath path, GameState s, int end, double margin)
    {
        for (int k = 1; k <= end; k++)
        {
            var q = path.Pos[k];
            for (int j = 0; j < s.Opp.Length; j++)
            {
                var o = s.Opp[j];
                var pc = _cfg.Opp[j];
                // střed dosahu se posouvá s rychlostí soupeře (jen krátce, než stihne zatočit)
                var center = o.Pos + o.Vel * (Step * Math.Min(k, 6) * 0.6);
                double need = (q - center).Len - (pc.Radius + _cfg.BallRadius) - margin;
                if (need <= _sprint[Math.Min(k, _sprint.Length - 1)]) return k;
            }
        }
        return -1;
    }

    double ScoreKick(BallPath path, GameState s)
    {
        int end = path.GoalStep >= 0 ? path.GoalStep : path.Steps;
        int caught = CaughtAt(path, s, end);
        _kind = caught >= 0 ? 4 : 3;
        if (path.GoalStep >= 0 && caught < 0)
        {
            _kind = 1;
            return path.GoalForUs ? 1000 - path.GoalStep : -1000;
        }
        var stop = path.Pos[caught >= 0 ? caught : end];
        double score = stop.X;
        // zachycení blízko naší branky je nebezpečné, volná dráha je bonus
        if (caught >= 0) score -= 4 + Math.Max(0, -stop.X) * 0.3;
        else score += 3;
        return score;
    }

    /// <summary>Jako ScoreKick, navíc pozná přihrávku: spoluhráč je na dráze míče s předstihem a dřív než soupeř.</summary>
    double ScoreKickV2(BallPath path, GameState s, int self)
    {
        int end = path.GoalStep >= 0 ? path.GoalStep : path.Steps;
        int caught = path.GoalStep >= 0 && path.GoalForUs ? CaughtAt(path, s, end, _p.ShotMargin) : CaughtAt(path, s, end);
        _kind = 4;
        if (path.GoalStep >= 0 && caught < 0)
        {
            _kind = 1;
            return path.GoalForUs ? 1000 - path.GoalStep : -1000;
        }

        int limit = caught >= 0 ? caught - 1 : end;
        for (int k = 3; k <= limit; k++)
        {
            var q = path.Pos[k];
            for (int i = 0; i < s.Me.Length; i++)
            {
                if (i == self) continue;
                var m = s.Me[i];
                var center = m.Pos + m.Vel * (Step * Math.Min(k, 6) * 0.6);
                double need = (q - center).Len - 0.6;
                if (need <= _sprint[Math.Max(0, Math.Min(k - _p.ReceiveSlack, _sprint.Length - 1))])
                { _kind = 2; return Value(q) + _p.PassBonus; }
            }
        }
        var stop = path.Pos[caught >= 0 ? caught : end];
        if (caught >= 0) return Value(stop) - _p.LossPenalty - Math.Max(0, -stop.X) * 0.3;
        // míč bez pána: rozhodne, kdo to k němu má blíž, až se zastaví
        double mine = double.MaxValue, theirs = double.MaxValue;
        foreach (var m in s.Me) mine = Math.Min(mine, (m.Pos - stop).Len);
        foreach (var o in s.Opp) theirs = Math.Min(theirs, (o.Pos - stop).Len);
        if (mine + _p.FreeBallEdge < theirs) _kind = 3;
        return mine + _p.FreeBallEdge < theirs
            ? Value(stop) + _p.PassBonus * 0.5
            : Value(stop) - _p.LossPenalty * 0.7 - Math.Max(0, -stop.X) * 0.3;
    }
}
