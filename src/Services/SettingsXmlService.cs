using System.Xml.Linq;

namespace DdWidget.Services;

public enum StatMethod
{
    ThreeD6,
    FourD6DropLowest
}

public sealed class SettingsXmlService
{
    public const string RootElementName = "Settings";

    /// <summary>
    /// When settings.xml is missing, defaults to FourD6DropLowest.
    /// When present but StatBlock is unknown, returns failure.
    /// </summary>
    public SettingsResult Load(string xmlPath)
    {
        if (!File.Exists(xmlPath))
        {
            return SettingsResult.Ok(StatMethod.FourD6DropLowest);
        }

        try
        {
            var doc = XDocument.Load(xmlPath, LoadOptions.SetLineInfo);
            var root = doc.Root;
            if (root is null || !string.Equals(root.Name.LocalName, RootElementName, StringComparison.OrdinalIgnoreCase))
            {
                return SettingsResult.Fail($"Root element must be <{RootElementName}>.");
            }

            var raw =
                root.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "StatBlock", StringComparison.OrdinalIgnoreCase))
                    ?.Value?.Trim()
                ?? root.Attribute("StatBlock")?.Value?.Trim()
                ?? string.Empty;

            if (string.IsNullOrEmpty(raw))
            {
                return SettingsResult.Ok(StatMethod.FourD6DropLowest);
            }

            if (!TryParseStatMethod(raw, out var method))
            {
                return SettingsResult.Fail(
                    $"Unknown StatBlock value \"{raw}\". Use 3d6 or 4d6DropLowest (aliases: 4d6dl1, 4d6 drop lowest).");
            }

            return SettingsResult.Ok(method);
        }
        catch (Exception ex)
        {
            return SettingsResult.Fail($"Could not read settings.xml: {ex.Message}");
        }
    }

    public static bool TryParseStatMethod(string raw, out StatMethod method)
    {
        method = StatMethod.FourD6DropLowest;
        var n = raw.Trim();
        var compact = new string(n.Where(c => !char.IsWhiteSpace(c)).ToArray());

        if (compact.Equals("3d6", StringComparison.OrdinalIgnoreCase))
        {
            method = StatMethod.ThreeD6;
            return true;
        }

        if (compact.Equals("4d6dl1", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (n.Contains("4d6", StringComparison.OrdinalIgnoreCase))
        {
            if (n.Contains("drop", StringComparison.OrdinalIgnoreCase)
                || n.Contains("dl1", StringComparison.OrdinalIgnoreCase)
                || n.Contains("lowest", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}

public sealed class SettingsResult
{
    public bool Success { get; init; }
    public StatMethod StatMethod { get; init; }
    public string? ErrorMessage { get; init; }

    public static SettingsResult Ok(StatMethod method) =>
        new() { Success = true, StatMethod = method };

    public static SettingsResult Fail(string message) =>
        new() { Success = false, ErrorMessage = message };
}
