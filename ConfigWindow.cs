using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using System;
using System.Linq;
using System.Numerics;

namespace DDWayfinder;

internal sealed class ConfigWindow : Window
{
    private readonly Plugin plugin;
    private long enabledAt = -1000;

    internal ConfigWindow(Plugin plugin)
        : base("DD Wayfinder##DDWayfinder")
    {
        this.plugin = plugin;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(470, 420),
            MaximumSize = new Vector2(760, 760)
        };
        RespectCloseHotkey = true;
    }

    public override void Draw()
    {
        var service = plugin.Service;
        var readyColor = service.IsReady
            ? new Vector4(0.35f, 0.9f, 0.45f, 1f)
            : new Vector4(1f, 0.35f, 0.3f, 1f);

        ImGui.TextColored(readyColor, service.IsReady ? "移動関数: 検出済み" : "移動関数: 検出失敗");
        if (!service.IsEnabled)
            ImGui.TextDisabled("Y補正は無効です");
        else if (service.SafetyState == "ディープダンジョン外のため停止")
            ImGui.TextColored(new Vector4(1f, 0.52f, 0.32f, 1f), service.SafetyState);
        else
            ImGui.TextWrapped($"現在の制御状態: {service.SafetyState}");

        if (service.LastError is not null)
            ImGui.TextColored(new Vector4(1f, 0.35f, 0.3f, 1f), service.LastError);

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        ImGui.TextColored(new Vector4(1f, 0.72f, 0.25f, 1f), "注意");
        ImGui.TextWrapped("移動送信データを書き換える機能です。サーバー補正、切断、ゲーム更新後の非互換が起こり得ます。");

        if (IsIChingLoaded())
        {
            ImGui.TextColored(new Vector4(1f, 0.5f, 0.25f, 1f),
                "I-Ching-GLを検出しました。I-Ching側の同じY移動機能とは同時に有効化しないでください。");
        }

        ImGui.Spacing();
        var enabled = service.IsEnabled;
        if (ImGui.Checkbox("機能を有効にする", ref enabled))
        {
            if (plugin.SetEnabled(enabled) && enabled)
                enabledAt = Environment.TickCount64;
        }
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("この設定は送信データに作用します。画面上の高さには反映されません。");

        var fade = Math.Clamp((Environment.TickCount64 - enabledAt) / 200f, 0f, 1f);
        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * (0.4f + 0.6f * fade));
        try
        {
            DrawOffset();
        }
        finally
        {
            ImGui.PopStyleVar();
        }

        ImGui.Spacing();
        ImGui.Separator();
        DrawSpeed();
        ImGui.Separator();

        var pomander = plugin.Config.PauseDuringPomanders;
        if (ImGui.Checkbox("魔土器・変身中は補正を一時停止", ref pomander))
        {
            plugin.Config.PauseDuringPomanders = pomander;
            plugin.Service.RefreshSafetyState();
            plugin.Save();
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("AutoPalaceからの一時停止要求、または変身バフ中は座標補正を適用しません。手動の有効・無効設定は維持します。");
        var safety = plugin.Config.AutoDeepDungeonSafety;
        if (ImGui.Checkbox("ディープダンジョン安全制御", ref safety))
        {
            plugin.Config.AutoDeepDungeonSafety = safety;
            plugin.Service.RefreshSafetyState();
            plugin.Save();
        }

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("DD外、安全地帯、10階ごとの区切り、B99終端、階層未取得時には補正しません。");

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextDisabled("コマンド: /ddway（旧 /ymove も使用可）");
        ImGui.TextDisabled("初回導入時は無効、補正値は0です。");
    }

    private void DrawOffset()
    {
        var offset = plugin.Config.VerticalOffset;
        ImGui.SetNextItemWidth(300);
        if (ImGui.SliderFloat("Y補正値", ref offset, -10f, 10f, "%.1f"))
            SetOffset(offset);

        if (ImGui.Button("-1")) SetOffset(offset - 1f);
        ImGui.SameLine();
        if (ImGui.Button("+1")) SetOffset(offset + 1f);
        ImGui.SameLine();
        if (ImGui.Button("0に戻す")) SetOffset(0f);
        ImGui.SameLine();
        if (ImGui.Button("-7に設定")) SetOffset(-7f);
        ImGui.SameLine();
        ImGui.Text($"設定値 {plugin.Config.VerticalOffset:+0.0;-0.0;0.0}");
    }

    private void DrawSpeed()
    {
        var speed = plugin.Speed;
        ImGui.Text("移動速度");
        ImGui.TextColored(speed.IsReady
            ? new Vector4(0.35f, 0.9f, 0.45f, 1f)
            : new Vector4(1f, 0.35f, 0.3f, 1f),
            speed.IsReady ? "速度関数: 検出済み" : "速度関数: 検出失敗");
        if (speed.LastError is not null)
            ImGui.TextColored(new Vector4(1f, 0.35f, 0.3f, 1f), speed.LastError);

        var enabled = speed.IsEnabled;
        if (ImGui.Checkbox("移動速度を加算する", ref enabled))
            plugin.SetSpeedEnabled(enabled);

        var increase = plugin.Config.SpeedIncrease;
        ImGui.SetNextItemWidth(300);
        if (ImGui.SliderFloat("加算値", ref increase, 0f, 5f, "%.2f"))
            SetSpeedIncrease(increase);
        if (ImGui.Button("+1##SpeedIncrease")) AdjustSpeedIncrease(1f);
        ImGui.SameLine();
        if (ImGui.Button("-1##SpeedIncrease")) AdjustSpeedIncrease(-1f);
        ImGui.SameLine();
        if (ImGui.Button("+0.1##SpeedIncrease")) AdjustSpeedIncrease(0.1f);
        ImGui.SameLine();
        if (ImGui.Button("-0.1##SpeedIncrease")) AdjustSpeedIncrease(-0.1f);
        ImGui.Text($"元の速度: {speed.LastOriginalSpeed:F2}  加算値: {plugin.Config.SpeedIncrease:F2}");
        ImGui.TextDisabled("ディープダンジョン・PvPで指定の速度変化ステータス中は加算を停止します。");

        var acceleration = plugin.Config.MaxAcceleration;
        if (speed.IsAccelerationReady)
        {
            if (ImGui.Checkbox("最大加速度", ref acceleration))
            {
                plugin.Config.MaxAcceleration = acceleration;
                plugin.Save();
            }
        }
        else
        {
            ImGui.TextDisabled("最大加速度: 関数を検出できませんでした");
        }
    }

    private void SetSpeedIncrease(float value)
    {
        value = float.IsFinite(value) ? Math.Clamp(value, 0f, 5f) : 0f;
        if (plugin.Config.SpeedIncrease == value) return;
        plugin.Config.SpeedIncrease = value;
        plugin.Save();
    }

    private void AdjustSpeedIncrease(float delta) =>
        SetSpeedIncrease(MathF.Round(plugin.Config.SpeedIncrease + delta, 2));

    private void SetOffset(float offset)
    {
        offset = float.IsFinite(offset) ? Math.Clamp(offset, -10f, 10f) : 0f;
        if (plugin.Config.VerticalOffset == offset) return;
        plugin.Config.VerticalOffset = offset;
        plugin.Save();
    }

    private static bool IsIChingLoaded() => AppDomain.CurrentDomain.GetAssemblies().Any(assembly =>
    {
        var name = assembly.GetName().Name;
        return name is "I-Ching-GL" or "SirenAuth";
    });
}
