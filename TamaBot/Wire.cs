using System.Globalization;
using System.Text;
using System.Text.Json;

namespace TamaBot;

/// <summary>Zprávy protokolu, které bot posílá (hello, action), a jejich zpětné čtení ze záznamu.</summary>
public static class Wire
{
    /// <summary>Zpráva hello. teamSizes = počty hráčů na tým, které bot umí (od 27. 11.; null = pole se neposílá, server bere [3]).</summary>
    public static string Hello(string name, string? opponent, int? matches, int[]? teamSizes = null)
    {
        using var ms = new MemoryStream();
        using (var w = new Utf8JsonWriter(ms))
        {
            w.WriteStartObject();
            w.WriteString("type", "hello");
            w.WriteNumber("protocol", 2);
            w.WriteString("name", name);
            if (opponent != null) w.WriteString("opponent", opponent);
            if (matches != null) w.WriteNumber("matches", matches.Value);
            if (teamSizes != null)
            {
                w.WriteStartArray("teamSizes");
                foreach (int n in teamSizes) w.WriteNumberValue(n);
                w.WriteEndArray();
            }
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    public static string Action(int step, ReadOnlySpan<PlayerAction> actions)
    {
        var sb = new StringBuilder(256);
        sb.Append("{\"type\":\"action\",\"step\":").Append(step).Append(",\"actions\":");
        AppendActions(sb, actions);
        sb.Append('}');
        return sb.ToString();
    }

    public static void AppendActions(StringBuilder sb, ReadOnlySpan<PlayerAction> actions)
    {
        sb.Append('[');
        for (var i = 0; i < actions.Length; i++)
        {
            var a = actions[i];
            if (i > 0) sb.Append(',');
            sb.Append("{\"ax\":").Append(Num(a.Accel.X)).Append(",\"ay\":").Append(Num(a.Accel.Y)).Append(",\"kick\":");
            if (a.Kick is { } k)
                sb.Append("{\"dx\":").Append(Num(k.Dir.X)).Append(",\"dy\":").Append(Num(k.Dir.Y)).Append(",\"power\":").Append(Num(k.Power)).Append('}');
            else
                sb.Append("null");
            if (a.Burst) sb.Append(",\"burst\":true");
            sb.Append('}');
        }
        sb.Append(']');
    }

    /// <summary>Pole akcí ve tvaru protokolu (prvek actions zprávy action).</summary>
    public static PlayerAction[] ParseActions(JsonElement arr)
    {
        var res = new PlayerAction[arr.GetArrayLength()];
        for (var i = 0; i < res.Length; i++)
        {
            var e = arr[i];
            res[i].Accel = new Vec(e.GetProperty("ax").GetDouble(), e.GetProperty("ay").GetDouble());
            if (e.TryGetProperty("kick", out var k) && k.ValueKind == JsonValueKind.Object)
                res[i].Kick = new Kick
                {
                    Dir = new Vec(k.GetProperty("dx").GetDouble(), k.GetProperty("dy").GetDouble()),
                    Power = k.GetProperty("power").GetDouble(),
                };
            res[i].Burst = e.TryGetProperty("burst", out var b) && b.ValueKind == JsonValueKind.True;
        }
        return res;
    }

    /// <summary>Nejkratší zápis, který se načte zpět na tutéž hodnotu; nekonečna a NaN jako 0.</summary>
    public static string Num(double v) => double.IsFinite(v) ? (v == 0 ? "0" : v.ToString("R", CultureInfo.InvariantCulture)) : "0";
}
