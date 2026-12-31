using Dalamud;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using System;
using System.Collections.Generic;

namespace DDWayfinder;

internal sealed class SpeedService : IDisposable
{
    // Decoded from the locally installed I-Ching-GL Configuration.SpeedAddress.
    private const string SpeedSignature =
        "40 57 48 83 EC ?? 48 8B F9 48 8B 49 ?? 48 8B 01 FF 90 ?? ?? ?? ?? 48 85 C0 75";
    private const string AccelerationSignature =
        "40 ?? 48 ?? ?? ?? 80 79 ?? ?? 48 ?? ?? 0f 84 ?? ?? ?? ?? 48 89 7c 24 ?? 48 ?? ?? ??";

    private static readonly HashSet<uint> RestrictedStatuses = new()
    {
        14, 67, 181, 240, 436, 484, 502, 623, 674, 709, 1073, 1107, 1114,
        1141, 1147, 1259, 1344, 1394, 1595, 1790, 1796, 1935, 2099, 2158,
        2391, 2551, 2662, 2731, 3167, 3284, 3472, 3473, 3548, 3943,
        3948, 4334, 4341
    };

    private delegate float SpeedDelegate(long address);
    private delegate void AccelerationDelegate(long address);

    private readonly Configuration config;
    private readonly ICondition condition;
    private readonly IClientState clientState;
    private readonly IObjectTable objectTable;
    private readonly IPluginLog log;
    private Hook<SpeedDelegate>? speedHook;
    private Hook<AccelerationDelegate>? accelerationHook;

    internal bool IsReady => speedHook is not null;
    internal bool IsEnabled => speedHook?.IsEnabled == true;
    internal bool IsAccelerationReady => accelerationHook is not null;
    internal float LastOriginalSpeed { get; private set; }
    internal string? LastError { get; private set; }

    internal SpeedService(Configuration config, IGameInteropProvider interop,
        ISigScanner scanner, ICondition condition, IClientState clientState,
        IObjectTable objectTable, IPluginLog log)
    {
        this.config = config;
        this.condition = condition;
        this.clientState = clientState;
        this.objectTable = objectTable;
        this.log = log;

        try
        {
            speedHook = interop.HookFromAddress<SpeedDelegate>(scanner.ScanText(SpeedSignature), SpeedDetour);
        }
        catch (Exception exception)
        {
            LastError = $"速度関数を検出できませんでした: {exception.Message}";
            log.Error(exception, "Failed to initialize speed hook.");
        }

        try
        {
            accelerationHook = interop.HookFromAddress<AccelerationDelegate>(
                scanner.ScanText(AccelerationSignature), AccelerationDetour);
        }
        catch (Exception exception)
        {
            log.Warning(exception, "Maximum acceleration hook is unavailable.");
        }
    }

    internal bool SetEnabled(bool enabled)
    {
        if (!enabled)
        {
            accelerationHook?.Disable();
            speedHook?.Disable();
            config.SpeedEnabled = false;
            return true;
        }

        if (!IsReady) return false;
        try
        {
            speedHook!.Enable();
            if (accelerationHook is not null)
            {
                try
                {
                    accelerationHook.Enable();
                }
                catch (Exception exception)
                {
                    accelerationHook.Dispose();
                    accelerationHook = null;
                    log.Warning(exception, "Maximum acceleration hook could not be enabled.");
                }
            }
            config.SpeedEnabled = true;
            LastError = null;
            return true;
        }
        catch (Exception exception)
        {
            accelerationHook?.Disable();
            speedHook?.Disable();
            config.SpeedEnabled = false;
            LastError = $"速度フックを有効化できませんでした: {exception.Message}";
            log.Error(exception, "Failed to enable speed hooks.");
            return false;
        }
    }

    public void Dispose()
    {
        accelerationHook?.Disable();
        speedHook?.Disable();
        accelerationHook?.Dispose();
        speedHook?.Dispose();
    }

    private float SpeedDetour(long address)
    {
        var original = speedHook!.Original(address);
        LastOriginalSpeed = original;
        try
        {
            if (!config.SpeedEnabled || !clientState.IsLoggedIn
                || !condition[ConditionFlag.InDeepDungeon] || !float.IsFinite(original))
                return original;

            var player = objectTable.LocalPlayer;
            if (player is null) return original;

            if (condition[ConditionFlag.InDeepDungeon] || clientState.IsPvP)
                foreach (var status in player.StatusList)
                    if (RestrictedStatuses.Contains(status.StatusId))
                        return original;

            var increase = config.SpeedIncrease;
            return float.IsFinite(increase) && increase >= 0f && increase <= 5f
                ? original + increase : original;
        }
        catch (Exception exception)
        {
            log.Error(exception, "Speed detour failed.");
            return original;
        }
    }

    private void AccelerationDetour(long address)
    {
        try
        {
            if (config.SpeedEnabled && config.MaxAcceleration
                && clientState.IsLoggedIn && condition[ConditionFlag.InDeepDungeon] && address != 0)
                SafeMemory.Write<float>((nint)address + 0x44, 100f);
        }
        catch (Exception exception)
        {
            log.Error(exception, "Maximum acceleration write failed.");
        }
        accelerationHook!.Original(address);
    }
}
