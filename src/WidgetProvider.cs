using DdWidget.Models;
using DdWidget.Services;
using Microsoft.Windows.Widgets.Providers;
using System.Runtime.InteropServices;

namespace DdWidget;

[ComVisible(true)]
[ComDefaultInterface(typeof(IWidgetProvider))]
[Guid("4B8F2C61-9D3E-4F1A-B7C8-5E6D0A1B2C3D")]
internal sealed class WidgetProvider : IWidgetProvider
{
    public const string DefinitionId = "D_D_NPC_Widget";

    private readonly Lock _sync = new();
    private readonly Dictionary<string, CompactWidgetInfo> _runningWidgets = new(StringComparer.Ordinal);
    private readonly RacesXmlService _racesXml = new();
    private readonly SettingsXmlService _settingsXml = new();

    private static readonly ManualResetEvent EmptyWidgetListEvent = new(false);

    private static readonly Lazy<string> MainTemplate = new(() => LoadTemplate("Templates/NpcTemplate.json"));
    private static readonly Lazy<string> ErrorTemplate = new(() => LoadTemplate("Templates/ErrorTemplate.json"));

    public WidgetProvider()
    {
        RecoverRunningWidgets();
    }

    public void CreateWidget(WidgetContext widgetContext)
    {
        Console.WriteLine($"CreateWidget {widgetContext.Id} def {widgetContext.DefinitionId}");
        if (!string.Equals(widgetContext.DefinitionId, DefinitionId, StringComparison.Ordinal))
        {
            return;
        }

        GetOrCreateWidget(widgetContext, null);
        GenerateAndSend(widgetContext.Id, pickNewRandom: true);
    }

    public void DeleteWidget(string widgetId, string customState)
    {
        lock (_sync)
        {
            _runningWidgets.Remove(widgetId);
            if (_runningWidgets.Count == 0)
            {
                EmptyWidgetListEvent.Set();
            }
        }
    }

    public void OnActionInvoked(WidgetActionInvokedArgs actionInvokedArgs)
    {
        var widgetId = actionInvokedArgs.WidgetContext.Id;
        if (!HasWidget(widgetId))
        {
            return;
        }

        if (string.Equals(actionInvokedArgs.Verb, "copy", StringComparison.Ordinal))
        {
            TryCopyToClipboard(widgetId);
            return;
        }

        if (string.Equals(actionInvokedArgs.Verb, "refresh", StringComparison.Ordinal))
        {
            GenerateAndSend(widgetId, pickNewRandom: true);
        }
    }

    public void OnWidgetContextChanged(WidgetContextChangedArgs contextChangedArgs)
    {
        Console.WriteLine($"ContextChanged {contextChangedArgs.WidgetContext.Id}");
        ResendCurrentWidget(contextChangedArgs.WidgetContext.Id);
    }

    public void Activate(WidgetContext widgetContext)
    {
        Console.WriteLine($"Activate {widgetContext.Id}");
        if (!string.Equals(widgetContext.DefinitionId, DefinitionId, StringComparison.Ordinal))
        {
            return;
        }

        GetOrCreateWidget(widgetContext, null);
        ResendCurrentWidget(widgetContext.Id);
        _ = Task.Run(() =>
        {
            try
            {
                GenerateAndSend(widgetContext.Id, pickNewRandom: true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Activate refresh failed: {ex}");
            }
        });
    }

    public void Deactivate(string widgetId)
    {
        Console.WriteLine($"Deactivate {widgetId}");
    }

    public static WaitHandle GetEmptyWidgetListEvent() => EmptyWidgetListEvent;

    private void ResendCurrentWidget(string widgetId)
    {
        var snapshot = GetWidgetSnapshot(widgetId);
        if (snapshot is null)
        {
            return;
        }

        if (WidgetNpcState.TryParse(snapshot.CustomState, out var state) && state is not null)
        {
            var update = new WidgetUpdateRequestOptions(widgetId)
            {
                Template = MainTemplate.Value,
                Data = BuildNpcData(state),
                CustomState = snapshot.CustomState
            };
            WidgetManager.GetDefault().UpdateWidget(update);
        }
    }

    private void GenerateAndSend(string widgetId, bool pickNewRandom)
    {
        try
        {
            var settingsRes = _settingsXml.Load(DdWidgetPaths.SettingsFilePath);
            if (!settingsRes.Success)
            {
                SendErrorWidget(widgetId, settingsRes.ErrorMessage ?? "Invalid settings.xml.");
                return;
            }

            var racesRes = _racesXml.Load(DdWidgetPaths.RacesFilePath);
            if (!racesRes.Success || racesRes.Races.Count == 0)
            {
                SendErrorWidget(widgetId, racesRes.ErrorMessage ?? "No races configured.");
                return;
            }

            var races = racesRes.Races;
            WidgetNpcState? state;

            if (!pickNewRandom && WidgetNpcState.TryParse(GetCustomStateLocked(widgetId), out var prev) && prev is not null)
            {
                state = prev;
            }
            else
            {
                int? avoid = null;
                if (pickNewRandom && WidgetNpcState.TryParse(GetCustomStateLocked(widgetId), out var old) && old is not null)
                {
                    avoid = old.RaceIndex;
                }

                var rng = new Random();
                var gen = NpcGenerator.TryGenerate(races, settingsRes.StatMethod, avoid, rng);
                if (gen.State is null)
                {
                    SendErrorWidget(widgetId, gen.Error ?? "Could not generate NPC.");
                    return;
                }

                state = gen.State;
            }

            var customJson = WidgetNpcState.Serialize(state);

            lock (_sync)
            {
                if (!_runningWidgets.TryGetValue(widgetId, out var widget))
                {
                    return;
                }

                widget.CustomState = customJson;
            }

            var update = new WidgetUpdateRequestOptions(widgetId)
            {
                Template = MainTemplate.Value,
                Data = BuildNpcData(state),
                CustomState = customJson
            };

            WidgetManager.GetDefault().UpdateWidget(update);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GenerateAndSend failed: {ex}");
            try
            {
                SendErrorWidget(widgetId, $"Widget error: {ex.Message}");
            }
            catch (Exception ex2)
            {
                Console.WriteLine($"SendErrorWidget also failed: {ex2}");
            }
        }
    }

    private string GetCustomStateLocked(string widgetId)
    {
        lock (_sync)
        {
            return _runningWidgets.TryGetValue(widgetId, out var w) ? w.CustomState : string.Empty;
        }
    }

    private void TryCopyToClipboard(string widgetId)
    {
        string json;
        lock (_sync)
        {
            json = _runningWidgets.TryGetValue(widgetId, out var w) ? w.CustomState : string.Empty;
        }

        if (!WidgetNpcState.TryParse(json, out var state) || state is null)
        {
            return;
        }

        try
        {
            ClipboardSta.SetText(state.ClipboardText);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Copy failed: {ex.Message}");
        }
    }

    private void RecoverRunningWidgets()
    {
        Console.WriteLine("Recovering widgets...");
        try
        {
            var infos = WidgetManager.GetDefault().GetWidgetInfos();
            if (infos is null)
            {
                return;
            }

            lock (_sync)
            {
                foreach (var info in infos)
                {
                    var context = info.WidgetContext;
                    if (!string.Equals(context.DefinitionId, DefinitionId, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    _runningWidgets[context.Id] = new CompactWidgetInfo
                    {
                        WidgetId = context.Id,
                        DefinitionId = context.DefinitionId,
                        CustomState = string.IsNullOrWhiteSpace(info.CustomState) ? string.Empty : info.CustomState
                    };
                }

                if (_runningWidgets.Count == 0)
                {
                    EmptyWidgetListEvent.Set();
                }
                else
                {
                    EmptyWidgetListEvent.Reset();
                }
            }
        }
        catch
        {
            // WidgetManager may fail before host activation.
        }
    }

    private CompactWidgetInfo GetOrCreateWidget(WidgetContext context, string? customState)
    {
        lock (_sync)
        {
            if (_runningWidgets.TryGetValue(context.Id, out var existing))
            {
                if (!string.IsNullOrWhiteSpace(customState))
                {
                    existing.CustomState = customState;
                }

                return Clone(existing);
            }

            var created = new CompactWidgetInfo
            {
                WidgetId = context.Id,
                DefinitionId = context.DefinitionId,
                CustomState = string.IsNullOrWhiteSpace(customState) ? string.Empty : customState
            };

            _runningWidgets[created.WidgetId] = created;
            EmptyWidgetListEvent.Reset();
            return Clone(created);
        }
    }

    private bool HasWidget(string widgetId)
    {
        lock (_sync)
        {
            return _runningWidgets.ContainsKey(widgetId);
        }
    }

    private CompactWidgetInfo? GetWidgetSnapshot(string widgetId)
    {
        lock (_sync)
        {
            return _runningWidgets.TryGetValue(widgetId, out var widget) ? Clone(widget) : null;
        }
    }

    private void SendErrorWidget(string widgetId, string message)
    {
        var state = "";
        lock (_sync)
        {
            if (_runningWidgets.TryGetValue(widgetId, out var w))
            {
                state = w.CustomState;
            }
        }

        var data = $$"""{"errorMessage":"{{EscapeJson(message)}}"}""";
        var update = new WidgetUpdateRequestOptions(widgetId)
        {
            Template = ErrorTemplate.Value,
            Data = data,
            CustomState = state
        };

        WidgetManager.GetDefault().UpdateWidget(update);
    }

    private static string BuildNpcData(WidgetNpcState s) =>
        $$"""{"race":"{{EscapeJson(s.Race)}}","name":"{{EscapeJson(s.Name)}}","gender":"{{EscapeJson(s.Gender)}}","age":"{{EscapeJson(s.Age)}}","feature":"{{EscapeJson(s.DefiningFeature)}}","str":"{{EscapeJson(s.Str)}}","dex":"{{EscapeJson(s.Dex)}}","con":"{{EscapeJson(s.Con)}}","intScore":"{{EscapeJson(s.Int)}}","wis":"{{EscapeJson(s.Wis)}}","cha":"{{EscapeJson(s.Cha)}}"}""";

    private static string EscapeJson(string value) =>
        value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");

    private static string LoadTemplate(string relativePath)
    {
        var normalizedPath = relativePath.Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(AppContext.BaseDirectory, normalizedPath);
        return File.ReadAllText(fullPath);
    }

    private static CompactWidgetInfo Clone(CompactWidgetInfo widget) =>
        new()
        {
            WidgetId = widget.WidgetId,
            DefinitionId = widget.DefinitionId,
            CustomState = widget.CustomState
        };
}
