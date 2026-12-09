namespace TamaBot;

/// <summary>Mozky podle jména (živý bot i nástroje).</summary>
public static class BrainFactory
{
    /// <summary>Výchozí mozek bota: v3 převzatá z HinataBota.</summary>
    public const string Default = "v3";
    public static readonly string[] Names = ["v3", "v3b", "v2", "v1"];

    /// <summary>Mozek podle jména, obalený pojistkou KickoffGuard (vlastní výkop nejvýš 1 s, fair play).</summary>
    public static IBrain? Create(string name) => CreateRaw(name) is { } b ? new KickoffGuard(b) : null;

    /// <summary>Vnitřní mozek pod pojistkou výkopu (pro nástroje, které potřebují konkrétní třídu).</summary>
    public static IBrain Unwrap(IBrain b) => b is KickoffGuard g ? g.Inner : b;

    static IBrain? CreateRaw(string name)
    {
        // MOZEK:Klíč=hodnota,Klíč=hodnota mění parametry (jména polí TeamParams), např. v3:DribbleBonus=10
        int c = name.IndexOf(':');
        if (c > 0) return Preset(name[..c]) is { } p ? new TeamBrain(Parse(p, name[(c + 1)..])) : null;
        return Preset(name) is { } q ? new TeamBrain(q) : null;
    }

    static TeamParams? Preset(string name) => name switch
    {
        "v3" => TeamParams.V3,
        "v3b" => TeamParams.V3b,
        "v2" => TeamParams.V2,
        "v1" => TeamParams.V1,
        _ => null,
    };

    /// <summary>Parametry přepsané ze zápisu "Klíč=hodnota,Klíč=hodnota" (jména polí třídy parametrů).</summary>
    public static T Parse<T>(T p, string spec) where T : notnull
    {
        foreach (var part in spec.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=');
            var f = typeof(T).GetField(kv[0]) ?? throw new ArgumentException($"Neznámý parametr {kv[0]}");
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            object value = f.FieldType == typeof(bool) ? (object)bool.Parse(kv[1])
                : f.FieldType == typeof(int) ? (object)int.Parse(kv[1], inv)
                : double.Parse(kv[1], inv);
            f.SetValue(p, value);
        }
        return p;
    }
}
