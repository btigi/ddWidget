using System.Globalization;
using System.Xml.Linq;

namespace DdWidget.Services;

public sealed record RaceDefinition(string Name, string NamesFile, string GendersFile, string FeaturesFile, int AgeMin, int AgeMax);

public sealed class RacesXmlService
{
    public const string RootElementName = "Races";
    public const string RaceElementName = "Race";

    public RacesListResult Load(string xmlPath)
    {
        if (!File.Exists(xmlPath))
        {
            return RacesListResult.Fail(
                $"races.xml not found. Create the file under:{Environment.NewLine}{DdWidgetPaths.ConfigDirectory}");
        }

        try
        {
            var doc = XDocument.Load(xmlPath, LoadOptions.SetLineInfo);
            var root = doc.Root;
            if (root is null || !string.Equals(root.Name.LocalName, RootElementName, StringComparison.OrdinalIgnoreCase))
            {
                return RacesListResult.Fail($"Root element must be <{RootElementName}>.");
            }

            var races = new List<RaceDefinition>();
            foreach (var el in root.Elements().Where(e => string.Equals(e.Name.LocalName, RaceElementName, StringComparison.OrdinalIgnoreCase)))
            {
                var name = Attr(el, "name");
                var namesFile = Attr(el, "namesFile");
                var gendersFile = Attr(el, "gendersFile");
                var featuresFile = Attr(el, "featuresFile");
                var ageMinS = Attr(el, "ageMin");
                var ageMaxS = Attr(el, "ageMax");

                if (string.IsNullOrWhiteSpace(name)
                    || string.IsNullOrWhiteSpace(namesFile)
                    || string.IsNullOrWhiteSpace(gendersFile)
                    || string.IsNullOrWhiteSpace(featuresFile))
                {
                    return RacesListResult.Fail(
                        $"Each <{RaceElementName}> needs attributes: name, namesFile, gendersFile, featuresFile, ageMin, ageMax.");
                }

                if (!int.TryParse(ageMinS, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ageMin)
                    || !int.TryParse(ageMaxS, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ageMax))
                {
                    return RacesListResult.Fail($"Race \"{name}\" has invalid ageMin/ageMax.");
                }

                if (ageMin > ageMax)
                {
                    (ageMin, ageMax) = (ageMax, ageMin);
                }

                races.Add(new RaceDefinition(
                    name.Trim(),
                    namesFile.Trim(),
                    gendersFile.Trim(),
                    featuresFile.Trim(),
                    ageMin,
                    ageMax));
            }

            if (races.Count == 0)
            {
                return RacesListResult.Fail($"No <{RaceElementName}> entries in races.xml.");
            }

            return RacesListResult.Ok(races);
        }
        catch (Exception ex)
        {
            return RacesListResult.Fail($"Could not read races.xml: {ex.Message}");
        }
    }

    private static string Attr(XElement el, string localName) =>
        el.Attributes().FirstOrDefault(a => string.Equals(a.Name.LocalName, localName, StringComparison.OrdinalIgnoreCase))
            ?.Value?.Trim() ?? string.Empty;
}

public sealed class RacesListResult
{
    public bool Success { get; init; }
    public IReadOnlyList<RaceDefinition> Races { get; init; } = Array.Empty<RaceDefinition>();
    public string? ErrorMessage { get; init; }

    public static RacesListResult Ok(IReadOnlyList<RaceDefinition> races) =>
        new() { Success = true, Races = races };

    public static RacesListResult Fail(string message) =>
        new() { Success = false, ErrorMessage = message };
}
