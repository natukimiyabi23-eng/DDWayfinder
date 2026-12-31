using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.Command;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Plugin.Ipc;
using System;
using System.IO;
using System.Text.Json;

namespace DDWayfinder;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IGameInteropProvider Interop { get; private set; } = null!;
    [PluginService] internal static ISigScanner SigScanner { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] internal static IDtrBar DtrBar { get; private set; } = null!;

    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    private readonly ICallGateProvider<int,bool> pauseGate;
    private readonly ICallGateProvider<int,bool> legacyPauseGate;
    private readonly WindowSystem windowSystem = new("DDWayfinder");
    private readonly ConfigWindow configWindow;
    private readonly IDtrBarEntry dtrEntry;
    private DateTime? speedOutsideDeepDungeonSince;
    private string? lastDtrText;
    private string? lastDtrTooltip;

    internal Configuration Config { get; }
    internal YMoveService Service { get; }
    internal SpeedService Speed { get; }

    public Plugin()
    {
        Config = LoadConfiguration();
        Service = new YMoveService(Config, Framework, Interop, SigScanner, Condition, ClientState, Log, ObjectTable);
        Speed = new SpeedService(Config, Interop, SigScanner, Condition, ClientState, ObjectTable, Log);
        pauseGate = PluginInterface.GetIpcProvider<int,bool>("DDWayfinder.SuppressFor");
        pauseGate.RegisterFunc(Service.PauseFor);
        legacyPauseGate = PluginInterface.GetIpcProvider<int,bool>("YMoveStandalone.SuppressFor");
        legacyPauseGate.RegisterFunc(Service.PauseFor);
        configWindow = new ConfigWindow(this);

        windowSystem.AddWindow(configWindow);
        CommandManager.AddHandler("/ddway", new CommandInfo(OnCommand)
        {
            HelpMessage = "DD Wayfinderの設定を開閉します。"
        });
        CommandManager.AddHandler("/ymove", new CommandInfo(OnCommand)
        {
            HelpMessage = "DD Wayfinderの設定を開閉します（旧コマンド）。"
        });

        PluginInterface.UiBuilder.Draw += windowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += ToggleWindow;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleWindow;

        if (Config.Enabled && !Service.SetEnabled(true))
        {
            Config.Enabled = false;
            Save();
        }
        if (Config.SpeedEnabled && !Speed.SetEnabled(true))
        {
            Config.SpeedEnabled = false;
            Save();
        }
        dtrEntry = DtrBar.Get("DD Wayfinder Status");
        dtrEntry.Shown = true;
        dtrEntry.OnClick = click =>
        {
            if (click.ClickType == MouseClickType.Left)
                SetEnabled(!Service.IsEnabled);
            else if (click.ClickType == MouseClickType.Right)
                SetSpeedEnabled(!Speed.IsEnabled);
        };
        UpdateDtr();
        Framework.Update += OnFrameworkUpdate;
    }

    public void Dispose()
    {
        PluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleWindow;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleWindow;
        Framework.Update -= OnFrameworkUpdate;
        dtrEntry.Dispose();
        CommandManager.RemoveHandler("/ddway");
        CommandManager.RemoveHandler("/ymove");
        windowSystem.RemoveAllWindows();
        pauseGate.UnregisterFunc();
        legacyPauseGate.UnregisterFunc();
        Service.Dispose();
        Speed.Dispose();
    }

    internal void Save() => PluginInterface.SavePluginConfig(Config);

    private static Configuration LoadConfiguration()
    {
        if (PluginInterface.GetPluginConfig() is Configuration current)
            return current;

        var configDirectory = PluginInterface.ConfigFile.DirectoryName;
        if (configDirectory is null)
            return new Configuration();

        var legacyPath = Path.Combine(configDirectory, "YMoveStandalone.json");
        if (!File.Exists(legacyPath))
            return new Configuration();

        try
        {
            var migrated = JsonSerializer.Deserialize<Configuration>(File.ReadAllText(legacyPath));
            if (migrated is null)
                return new Configuration();
            migrated.Enabled = false;
            migrated.SpeedEnabled = false;
            PluginInterface.SavePluginConfig(migrated);
            Log.Information("Migrated settings from YMoveStandalone to DDWayfinder.");
            return migrated;
        }
        catch (Exception exception)
        {
            Log.Warning(exception, "Could not migrate YMoveStandalone settings.");
            return new Configuration();
        }
    }

    internal bool SetEnabled(bool enabled)
    {
        var changed = Service.SetEnabled(enabled);
        Config.Enabled = Service.IsEnabled;
        Save();
        UpdateDtr();
        return changed;
    }

    internal bool SetSpeedEnabled(bool enabled)
    {
        var changed = Speed.SetEnabled(enabled);
        Config.SpeedEnabled = Speed.IsEnabled;
        Save();
        UpdateDtr();
        return changed;
    }

    private void OnCommand(string _, string __) => ToggleWindow();
    private void ToggleWindow() => configWindow.Toggle();

    private void OnFrameworkUpdate(IFramework _)
    {
        UpdateDtr();
        if (!Speed.IsEnabled)
        {
            speedOutsideDeepDungeonSince = null;
            return;
        }

        if (ClientState.IsLoggedIn && Condition[ConditionFlag.InDeepDungeon])
        {
            speedOutsideDeepDungeonSince = null;
            return;
        }

        if (ClientState.IsLoggedIn && Condition[ConditionFlag.BetweenAreas])
        {
            speedOutsideDeepDungeonSince = null;
            return;
        }

        var now = DateTime.UtcNow;
        speedOutsideDeepDungeonSince ??= now;
        if (now - speedOutsideDeepDungeonSince.Value < TimeSpan.FromSeconds(2)) return;

        SetSpeedEnabled(false);
        speedOutsideDeepDungeonSince = null;
    }

    private void UpdateDtr()
    {
        var yOn = Service.IsEnabled;
        var speedOn = Speed.IsEnabled;
        var inDeepDungeon = ClientState.IsLoggedIn && Condition[ConditionFlag.InDeepDungeon];
        var yState = !yOn ? "OFF" : Service.CanApplyNow ? "ON" : "ON(休)";
        var speedState = !speedOn ? "OFF" : inDeepDungeon ? "ON" : "ON(休)";
        var text = $"DDW Y:{yState} S:{speedState}";
        if (text != lastDtrText)
        {
            dtrEntry.Text = text;
            lastDtrText = text;
        }

        var yDetail = yOn ? Service.SafetyState : "スイッチOFF";
        var speedDetail = !speedOn ? "スイッチOFF"
            : inDeepDungeon
                ? "スイッチON（DD内のみ適用）"
                : "スイッチON・DD外のため適用停止";
        var tooltip = $"Y座標補正: {yDetail}\n移動速度: {speedDetail}\n左クリック: Y補正をON/OFF\n右クリック: 移動速度をON/OFF\n設定画面: /ddway";
        if (tooltip != lastDtrTooltip)
        {
            dtrEntry.Tooltip = tooltip;
            lastDtrTooltip = tooltip;
        }
    }
}
