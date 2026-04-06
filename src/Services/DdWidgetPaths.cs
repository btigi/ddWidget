namespace DdWidget.Services;

public static class DdWidgetPaths
{
    public static string ConfigDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DdWidget");

    public static string RacesFilePath => Path.Combine(ConfigDirectory, "races.xml");

    public static string SettingsFilePath => Path.Combine(ConfigDirectory, "settings.xml");

    public static string ConfigHintForUser => ConfigDirectory;

    public static string ResolveConfigPath(string relativeOrAbsolute)
    {
        if (string.IsNullOrWhiteSpace(relativeOrAbsolute))
        {
            return relativeOrAbsolute;
        }

        var t = relativeOrAbsolute.Trim();
        return Path.IsPathRooted(t) ? Path.GetFullPath(t) : Path.GetFullPath(Path.Combine(ConfigDirectory, t));
    }
}
