namespace TamaBot;

/// <summary>
/// Pojistka fair play (autor, 2026-11-23): vlastní výkop se drží nejvýš 1 s (20 kroků), delší držení je zdržování hry.
/// Výkop podle 0.12.3/0.13 končí jen kopem, takže i vedení míče v kruhu bez kopu je držení. Když od začátku našeho
/// výkopu uplyne Limit kroků a nikdo z nás nekopl, hráč u míče přihraje nejvzdálenějšímu spoluhráči v poli
/// (střední silou, rychlost hráče započtená). Když na míč nikdo nedosáhne, nejbližší hráč k němu pomalu dojede
/// (s brzděním; dřívější „(b − m)·3“ ho naživo 113 kroků držel na kruhové dráze 1 m kolem míče, 2026-11-23). Hráče v dosahu,
/// který by do kopu pojistky z dosahu vyjel (naživo kmitání do strany 3,4 m/s, výkop 22 kroků), pojistka zastaví u míče.
/// Jestli výkop trvá, se bere jen z pozorování; kop vnitřního mozku se uzná, jen když je na předpovězeném stavu
/// proveditelný (dosah, odpočet, relativní rychlost), jinak ho pojistka přebije vlastním.
/// BrainFactory.Create obaluje každý mozek; mozky, které kopnou dřív, pojistka nijak neovlivní.
/// </summary>
public sealed class KickoffGuard(IBrain inner) : IBrain
{
    /// <summary>Od tolika kroků výkopu pojistka kope (kop se projeví v dalším kroku, výkop tedy skončí do 20. kroku).</summary>
    public const int Limit = 15;
    /// <summary>Od tolika kroků výkopu nejbližší hráč dojíždí k míči, když na něj nikdo nedosáhne (kop pak stihne do Limit).</summary>
    public const int Approach = 5;
    public IBrain Inner => inner;
    MatchConfig _cfg = new();
    SimWorld _sim = null!;
    PlayerAction[]?[] _sent = [];

    /// <summary>Kolikrát pojistka zasáhla (měření).</summary>
    public int Forced;

    public void StartMatch(MatchConfig cfg, ulong seed)
    {
        _cfg = cfg;
        _sim = new SimWorld(cfg);
        _sent = new PlayerAction[]?[2500];
        Forced = 0;
        inner.StartMatch(cfg, seed);
    }

    public PlayerAction[] Decide(GameState obs)
    {
        var acts = inner.Decide(obs);
        // levná předběžná podmínka nad pozorováním: náš výkop, který podle pozorování trvá aspoň Limit − zpoždění
        if (obs.KickoffMine == true && obs.KickoffLeft > 0 && Elapsed(obs) >= Approach)
        {
            try { Force(obs, acts, Elapsed(obs) >= Limit); } catch (Exception) { }
        }
        if (obs.Now >= 0 && obs.Now < _sent.Length) _sent[obs.Now] = acts;
        return acts;
    }

    /// <summary>Kroků od začátku našeho výkopu do teď (pozorování + zpoždění pozorování).</summary>
    int Elapsed(GameState obs) => _cfg.KickoffSteps - obs.KickoffLeft + Math.Max(0, obs.Now - obs.Step);

    static double Dot(Vec a, Vec c) => a.X * c.X + a.Y * c.Y;

    bool CanKick(Body me, PlayerConfig pc, Body b)
    {
        double d = (b.Pos - me.Pos).Len;
        return me.Cooldown == 0 && d > 1e-9 && d <= pc.Radius + _cfg.BallRadius + pc.KickReach - 0.01
               && (b.Vel - me.Vel).Len < pc.KickControlSpeed - 0.05;
    }

    void Force(GameState obs, PlayerAction[] acts, bool kickNow)
    {
        // trvání výkopu je už ověřené z pozorování (Decide); předpověď slouží jen k poloze hráčů a míče teď
        var s = _sim.Predict(obs, st => st >= 0 && st < _sent.Length ? _sent[st] : null);
        // náš kop v posledních krocích výkop už ukončil, jen ho pozorování ještě neukazuje: nic nepřepisovat
        // (naživo 2026-11-24 pojistka po kopu ve 14. kroku přepisovala akce v krocích 15–17)
        if (s.KickoffLeft <= 0 || s.KickoffMine != true) return;
        var b = s.Ball;
        for (int i = 0; i < acts.Length && i < s.Me.Length; i++)
            if (acts[i].Kick != null && CanKick(s.Me[i], _cfg.Me[i], b)) return;   // proveditelný kop vnitřního mozku
        int kicker = -1;
        for (int i = 0; i < s.Me.Length && i < acts.Length; i++)
        {
            var me = s.Me[i];
            if (CanKick(me, _cfg.Me[i], b) && (kicker < 0 || (b.Pos - me.Pos).Len < (b.Pos - s.Me[kicker].Pos).Len)) kicker = i;
        }
        // hráč u míče, který od něj odjíždí (radiálně rychleji než 0,3 m/s) nebo by do kopu pojistky při současné relativní
        // rychlosti z dosahu vyjel (naživo 2026-11-23 sunutí do strany, výkop 22 kroků), se dosahu ztratí: drž ho u míče
        bool leaving = false;
        if (kicker >= 0 && !kickNow)
        {
            var km = s.Me[kicker];
            var rel = km.Pos - b.Pos;
            int ahead = Math.Clamp(Limit - Elapsed(obs), 1, 6);
            double reach = _cfg.Me[kicker].Radius + _cfg.BallRadius + _cfg.Me[kicker].KickReach - 0.03;
            leaving = Dot(km.Vel - b.Vel, rel.Norm()) > 0.3 || (rel + (km.Vel - b.Vel) * (ahead * 0.05)).Len > reach;
        }
        if (kicker < 0 || leaving)
        {
            // nikdo nedosáhne: nejbližší hráč k míči dojede (rychlost klesá s mezerou do dosahu, příčná se zabrzdí)
            int near = kicker >= 0 ? kicker : 0;
            if (kicker < 0)
                for (int i = 1; i < s.Me.Length && i < acts.Length; i++)
                    if ((s.Me[i].Pos - b.Pos).Len < (s.Me[near].Pos - b.Pos).Len) near = i;
            var m = s.Me[near];
            var pcn = _cfg.Me[near];
            var to = b.Pos - m.Pos;
            double d = to.Len;
            double gap = d - (pcn.Radius + _cfg.BallRadius + 0.5 * pcn.KickReach);
            // brzdná dráha s polovičním zrychlením, nejméně 1 m/s (aby hráč k míči opravdu dojel)
            double brake = Math.Max(1.0, Math.Min(pcn.MaxSpeed, Math.Sqrt(pcn.MaxAccel * Math.Max(gap, 0))));
            // hráč už blíž než půl dosahu (jen odjíždí nebo čeká na odpočet): zastavit vůči míči, netlačit do něj
            double speed = gap <= 0 ? 0 : Math.Min(brake, Math.Max(1.0, gap * 5.0));
            var want = d > 1e-9 ? to * (speed / d) + b.Vel : b.Vel;
            acts[near].Accel = ((want - m.Vel) * 20).Clamp(pcn.MaxAccel);
            acts[near].Kick = null;
            return;
        }
        if (!kickNow) return;   // někdo na míč dosáhne: do Limit kroků má kop vnitřní mozek
        // přihrávka nejvzdálenějšímu spoluhráči v poli (brankář = nejblíž vlastní brance se vynechá, pokud je víc hráčů)
        var ownGoal = new Vec(-_cfg.FieldHalfLength, 0);
        int keeper = -1;
        if (s.Me.Length >= 3)
            for (int i = 0; i < s.Me.Length; i++)
                if (i != kicker && (keeper < 0 || (s.Me[i].Pos - ownGoal).Len < (s.Me[keeper].Pos - ownGoal).Len)) keeper = i;
        int mate = -1;
        for (int i = 0; i < s.Me.Length; i++)
            if (i != kicker && i != keeper && (mate < 0 || (s.Me[i].Pos - b.Pos).Len > (s.Me[mate].Pos - b.Pos).Len)) mate = i;
        var me2 = s.Me[kicker];
        var pc2 = _cfg.Me[kicker];
        var target = mate >= 0 ? s.Me[mate].Pos + new Vec(1.5, 0) : new Vec(10, 0);
        var dir = (target - b.Pos).Len > 0.3 ? (target - b.Pos).Norm() : new Vec(1, 0);
        double power = Math.Min(pc2.MaxKickPower, 4 + 1.2 * (target - b.Pos).Len);
        acts[kicker].Kick = _sim.Aim(me2.Vel, dir, power, pc2, out _);
        Forced++;
    }
}
