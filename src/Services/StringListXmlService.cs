using System.Xml.Linq;

namespace DdWidget.Services;

/// <summary>List files use root &lt;Items&gt; and child &lt;Item&gt; text nodes (same pattern as images.xml).</summary>
public sealed class StringListXmlService
{
    public const string RootElementName = "Items";
    public const string ItemElementName = "Item";

    public StringListResult Load(string xmlPath)
    {
        if (!File.Exists(xmlPath))
        {
            return StringListResult.Fail($"File not found:{Environment.NewLine}{xmlPath}");
        }

        try
        {
            var doc = XDocument.Load(xmlPath, LoadOptions.SetLineInfo);
            var root = doc.Root;
            if (root is null || !string.Equals(root.Name.LocalName, RootElementName, StringComparison.OrdinalIgnoreCase))
            {
                return StringListResult.Fail($"Root element must be <{RootElementName}> in:{Environment.NewLine}{xmlPath}");
            }

            var items = root.Elements()
                .Where(e => string.Equals(e.Name.LocalName, ItemElementName, StringComparison.OrdinalIgnoreCase))
                .Select(e => (e.Value ?? string.Empty).Trim())
                .Where(s => s.Length > 0 && !s.StartsWith('#'))
                .ToList();

            if (items.Count == 0)
            {
                return StringListResult.Fail($"No <{ItemElementName}> entries in:{Environment.NewLine}{xmlPath}");
            }

            return StringListResult.Ok(items);
        }
        catch (Exception ex)
        {
            return StringListResult.Fail($"Could not read:{Environment.NewLine}{xmlPath}{Environment.NewLine}{ex.Message}");
        }
    }
}

public sealed class StringListResult
{
    public bool Success { get; init; }
    public IReadOnlyList<string> Items { get; init; } = Array.Empty<string>();
    public string? ErrorMessage { get; init; }

    public static StringListResult Ok(IReadOnlyList<string> items) =>
        new() { Success = true, Items = items };

    public static StringListResult Fail(string message) =>
        new() { Success = false, ErrorMessage = message };
}
