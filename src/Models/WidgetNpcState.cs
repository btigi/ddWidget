using System.Text.Json;
using System.Text.Json.Serialization;

namespace DdWidget.Models;

public sealed class WidgetNpcState
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    [JsonPropertyName("ri")]
    public int RaceIndex { get; init; }

    [JsonPropertyName("race")]
    public string Race { get; init; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("gender")]
    public string Gender { get; init; } = string.Empty;

    [JsonPropertyName("age")]
    public string Age { get; init; } = string.Empty;

    [JsonPropertyName("feature")]
    public string DefiningFeature { get; init; } = string.Empty;

    [JsonPropertyName("str")]
    public string Str { get; init; } = string.Empty;

    [JsonPropertyName("dex")]
    public string Dex { get; init; } = string.Empty;

    [JsonPropertyName("con")]
    public string Con { get; init; } = string.Empty;

    [JsonPropertyName("int")]
    public string Int { get; init; } = string.Empty;

    [JsonPropertyName("wis")]
    public string Wis { get; init; } = string.Empty;

    [JsonPropertyName("cha")]
    public string Cha { get; init; } = string.Empty;

    [JsonPropertyName("clip")]
    public string ClipboardText { get; init; } = string.Empty;

    public static string Serialize(WidgetNpcState state) =>
        JsonSerializer.Serialize(state, JsonOptions);

    public static bool TryParse(string? json, out WidgetNpcState? state)
    {
        state = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            state = JsonSerializer.Deserialize<WidgetNpcState>(json, JsonOptions);
            return state is not null && !string.IsNullOrEmpty(state.ClipboardText);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static WidgetNpcState Create(
        int raceIndex,
        string race,
        string name,
        string gender,
        int age,
        string definingFeature,
        int str,
        int dex,
        int con,
        int intelligence,
        int wis,
        int cha)
    {
        var ageStr = age.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var s = str.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var d = dex.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var co = con.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var i = intelligence.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var w = wis.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var c = cha.ToString(System.Globalization.CultureInfo.InvariantCulture);

        var nl = Environment.NewLine;
        var clip =
            $"Race: {race}{nl}" +
            $"Name: {name}{nl}" +
            $"Gender: {gender}{nl}" +
            $"Age: {ageStr}{nl}" +
            $"Defining feature: {definingFeature}{nl}" +
            $"STR {s}  DEX {d}  CON {co}  INT {i}  WIS {w}  CHA {c}";

        return new WidgetNpcState
        {
            RaceIndex = raceIndex,
            Race = race,
            Name = name,
            Gender = gender,
            Age = ageStr,
            DefiningFeature = definingFeature,
            Str = s,
            Dex = d,
            Con = co,
            Int = i,
            Wis = w,
            Cha = c,
            ClipboardText = clip
        };
    }
}
