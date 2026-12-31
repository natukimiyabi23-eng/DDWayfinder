using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using System;
using System.Linq;
using System.Numerics;

namespace DDWayfinder;

internal sealed class ConfigWindow : Window
{
    private static readonly Vector4 Background = new(0.055f, 0.075f, 0.095f, 0.96f);
    private static readonly Vector4 Title = new(0.10f, 0.13f, 0.17f, 1f);
    private static readonly Vector4 Surface = new(0.09f, 0.13f, 0.17f, 1f);
    private static readonly Vector4 SurfaceHover = new(0.15f, 0.20f, 0.25f, 1f);
    private static readonly Vector4 Border = new(0.21f, 0.27f, 0.32f, 1f);
    private static readonly Vector4 Text = new(0.88f, 0.90f, 0.92f, 1f);
    private static readonly Vector4 Muted = new(0.63f, 0.68f, 0.72f, 1f);
    private static readonly Vector4 Gold = new(0.91f, 0.69f, 0.34f, 1f);
    private static readonly Vector4 GoldHover = new(1f, 0.78f, 0.42f, 1f);
    private static readonly Vector4 GoldPressed = new(0.76f, 0.54f, 0.24f, 1f);
    private static readonly Vector4 Good = new(0.50f, 0.82f, 0.60f, 1f);
    private static readonly Vector4 Error = new(1f, 0.40f, 0.36f, 1f);

    private readonly Plugin plugin;
    private int selectedTab;

    internal ConfigWindow(Plugin plugin)
        : base("DD Wayfinder##DDWayfinder")
    {
        this.plugin = plugin;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(560, 410),
            MaximumSize = new Vector2(900, 740)
        };
        RespectCloseHotkey = true;
    }

    public override void PreDraw()
    {
        ImGui.PushStyleColor(ImGuiCol.WindowBg, Background);
        ImGui.PushStyleColor(ImGuiCol.TitleBg, Title);
        ImGui.PushStyleColor(ImGuiCol.TitleBgActive, Title);
        ImGui.PushStyleColor(ImGuiCol.Text, Text);
        ImGui.PushStyleColor(ImGuiCol.TextDisabled, Muted);
        ImGui.PushStyleColor(ImGuiCol.Border, Border);
        ImGui.PushStyleColor(ImGuiCol.Separator, Border);
        ImGui.PushStyleColor(ImGuiCol.Button, Surface);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, SurfaceHover);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, Border);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, Surface);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, SurfaceHover);
        ImGui.PushStyleColor(ImGuiCol.SliderGrab, Gold);
        ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, GoldHover);
        ImGui.PushStyleColor(ImGuiCol.CheckMark, Gold);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(14, 12));
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(10, 7));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(8, 8));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 3f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f);
        base.PreDraw();
    }

    public override void PostDraw()
    {
        base.PostDraw();
        ImGui.PopStyleVar(6);
        ImGui.PopStyleColor(15);
    }

    public override void Draw()
    {
        DrawTabs();
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        switch (selectedTab)
        {
            case 1:
                DrawYCoordinateTab();
                break;
            case 2:
                DrawSpeedTab();
                break;
            case 3:
                DrawSafetyTab();
                break;
            default:
                DrawOverviewTab();
                break;
        }
    }

    private void DrawTabs()
    {
        DrawTab(0, "状況", 74);
        ImGui.SameLine();
        DrawTab(1, "Y補正", 84);
        ImGui.SameLine();
        DrawTab(2, "移動速度", 104);
        ImGui.SameLine();
        DrawTab(3, "安全設定", 104);
    }

    private void DrawTab(int tab, string label, float width)
    {
        var active = selectedTab == tab;
        ImGui.PushStyleColor(ImGuiCol.Button, active ? SurfaceHover : Background);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, SurfaceHover);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, SurfaceHover);
        ImGui.PushStyleColor(ImGuiCol.Text, active ? Gold : Muted);
        ImGui.PushStyleColor(ImGuiCol.Border, active ? Gold : Background);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, active ? 1f : 0f);
        if (ImGui.Button($"{label}##tab-{tab}", new Vector2(width, 30)))
            selectedTab = tab;
        ImGui.PopStyleVar();
        ImGui.PopStyleColor(5);
    }

    private void DrawOverviewTab()
    {
        var y = plugin.Service;
        var speed = plugin.Speed;

        Heading("操作");
        if (ActionButton(y.IsEnabled ? "Y補正を停止" : "Y補正を開始", "overview-y", !y.IsEnabled, 158))
            plugin.SetEnabled(!y.IsEnabled);
        ImGui.SameLine();
        if (ActionButton(speed.IsEnabled ? "速度加算を停止" : "速度加算を開始", "overview-speed", !speed.IsEnabled, 158))
            plugin.SetSpeedEnabled(!speed.IsEnabled);

        ImGui.Spacing();
        Heading("現在の状態");
        StatusLine("Y座標補正", y.IsReady, y.IsEnabled,
            y.IsReady ? y.SafetyState : "移動関数を検出できませんでした");
        StatusLine("移動速度", speed.IsReady, speed.IsEnabled,
            speed.IsReady ? $"加算値 +{plugin.Config.SpeedIncrease:F2} / 元の速度 {speed.LastOriginalSpeed:F2}" : "速度関数を検出できませんでした");

        ImGui.Spacing();
        Heading("注意");
        ColoredWrapped(Muted, "移動送信データを書き換えます。サーバー補正、切断、ゲーム更新後の非互換が起こり得ます。");
        if (IsIChingLoaded())
            ColoredWrapped(Error, "I-Ching-GLを検出しました。同じY移動機能を同時に有効化しないでください。");
        ColoredWrapped(Muted, "設定コマンド: /ddway（旧 /ymove も使用可）");
    }

    private void DrawYCoordinateTab()
    {
        var service = plugin.Service;
        Heading("Y座標補正");
        ColoredWrapped(Muted, "通常移動と戦闘移動の送信データに、指定したY補正値を加えます。");
        if (ActionButton(service.IsEnabled ? "Y補正を停止" : "Y補正を開始", "y-toggle", !service.IsEnabled, 158))
            plugin.SetEnabled(!service.IsEnabled);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("送信データに作用します。画面上の高さには反映されません。");

        ImGui.Spacing();
        StatusLine("状態", service.IsReady, service.IsEnabled,
            service.IsReady ? service.SafetyState : "移動関数を検出できませんでした");
        if (service.LastError is not null)
            ColoredWrapped(Error, service.LastError);

        ImGui.Spacing();
        Heading("補正値");
        var offset = plugin.Config.VerticalOffset;
        ImGui.SetNextItemWidth(360);
        if (ImGui.SliderFloat("##YOffsetSlider", ref offset, -10f, 10f, "%.1f"))
            SetOffset(offset);
        ImGui.SameLine();
        ImGui.Text($"{plugin.Config.VerticalOffset:+0.0;-0.0;0.0}");

        if (ImGui.Button("-1##YOffset", new Vector2(84, 34))) SetOffset(plugin.Config.VerticalOffset - 1f);
        ImGui.SameLine();
        if (ImGui.Button("+1##YOffset", new Vector2(84, 34))) SetOffset(plugin.Config.VerticalOffset + 1f);
        ImGui.SameLine();
        if (ImGui.Button("0に戻す##YOffset", new Vector2(102, 34))) SetOffset(0f);
        ImGui.SameLine();
        if (ImGui.Button("-7に設定##YOffset", new Vector2(105, 34))) SetOffset(-7f);
    }

    private void DrawSpeedTab()
    {
        var speed = plugin.Speed;
        Heading("移動速度");
        ColoredWrapped(Muted, "元の移動速度に設定値を加算します。");
        if (ActionButton(speed.IsEnabled ? "速度加算を停止" : "速度加算を開始", "speed-toggle", !speed.IsEnabled, 158))
            plugin.SetSpeedEnabled(!speed.IsEnabled);

        ImGui.Spacing();
        StatusLine("状態", speed.IsReady, speed.IsEnabled,
            speed.IsReady ? $"元の速度 {speed.LastOriginalSpeed:F2} / 加算値 +{plugin.Config.SpeedIncrease:F2}" : "速度関数を検出できませんでした");
        if (speed.LastError is not null)
            ColoredWrapped(Error, speed.LastError);

        ImGui.Spacing();
        Heading("加算値");
        var increase = plugin.Config.SpeedIncrease;
        ImGui.SetNextItemWidth(360);
        if (ImGui.SliderFloat("##SpeedIncreaseSlider", ref increase, 0f, 5f, "%.2f"))
            SetSpeedIncrease(increase);
        ImGui.SameLine();
        ImGui.Text($"+{plugin.Config.SpeedIncrease:F2}");

        if (ImGui.Button("+1##SpeedIncrease", new Vector2(84, 34))) AdjustSpeedIncrease(1f);
        ImGui.SameLine();
        if (ImGui.Button("-1##SpeedIncrease", new Vector2(84, 34))) AdjustSpeedIncrease(-1f);
        ImGui.SameLine();
        if (ImGui.Button("+0.1##SpeedIncrease", new Vector2(84, 34))) AdjustSpeedIncrease(0.1f);
        ImGui.SameLine();
        if (ImGui.Button("-0.1##SpeedIncrease", new Vector2(84, 34))) AdjustSpeedIncrease(-0.1f);

        ImGui.Spacing();
        ImGui.Separator();
        if (speed.IsAccelerationReady)
        {
            if (OptionButton("最大加速度", "acceleration", plugin.Config.MaxAcceleration))
            {
                plugin.Config.MaxAcceleration = !plugin.Config.MaxAcceleration;
                plugin.Save();
            }
        }
        else
            ColoredWrapped(Error, "最大加速度の関数を検出できませんでした。");
        ColoredWrapped(Muted, "速度加算と最大加速度はDD内のみ適用します。DDを出ると速度スイッチは自動でOFFになります。");
        ColoredWrapped(Muted, "DD内で指定の速度変化ステータス中は、速度の加算を停止します。");
    }

    private void DrawSafetyTab()
    {
        Heading("安全設定");
        ColoredWrapped(Muted, "Y座標補正を適用する状況を制御します。");

        if (OptionButton("魔土器・変身中はY補正を一時停止", "pomander", plugin.Config.PauseDuringPomanders))
        {
            plugin.Config.PauseDuringPomanders = !plugin.Config.PauseDuringPomanders;
            plugin.Service.RefreshSafetyState();
            plugin.Save();
        }
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("AutoPalaceからの一時停止要求や変身バフ中に補正を止めます。");

        if (OptionButton("ディープダンジョン安全制御", "dd-safety", plugin.Config.AutoDeepDungeonSafety))
        {
            plugin.Config.AutoDeepDungeonSafety = !plugin.Config.AutoDeepDungeonSafety;
            plugin.Service.RefreshSafetyState();
            plugin.Save();
        }
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("DD外、安全地帯、10階区切り、B99終端、階層未取得時にY補正を止めます。");

        ImGui.Spacing();
        Heading("制御状態");
        ColoredWrapped(plugin.Service.IsEnabled ? Gold : Muted, plugin.Service.IsEnabled ? plugin.Service.SafetyState : "Y座標補正は停止中です");
    }

    private static void Heading(string title)
    {
        ImGui.TextColored(Gold, title);
        ImGui.Separator();
    }

    private static void StatusLine(string label, bool ready, bool enabled, string detail)
    {
        ImGui.TextColored(ready && enabled ? Gold : Muted, ready && enabled ? "●" : "○");
        ImGui.SameLine();
        ImGui.TextColored(Text, label);
        ImGui.SameLine();
        ImGui.TextColored(ready ? (enabled ? Good : Muted) : Error, ready ? (enabled ? "稼働中" : "停止中") : "利用不可");
        ColoredWrapped(Muted, detail);
    }

    private static bool ActionButton(string label, string id, bool primary, float width)
    {
        ImGui.PushStyleColor(ImGuiCol.Button, primary ? Gold : Surface);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, primary ? GoldHover : SurfaceHover);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, primary ? GoldPressed : Border);
        ImGui.PushStyleColor(ImGuiCol.Text, primary ? Background : Text);
        var clicked = ImGui.Button($"{label}##{id}", new Vector2(width, 34));
        ImGui.PopStyleColor(4);
        return clicked;
    }

    private static bool OptionButton(string label, string id, bool enabled)
    {
        ImGui.Text(label);
        ImGui.SameLine();
        ImGui.SetCursorPosX(ImGui.GetWindowWidth() - 122f);
        ImGui.PushStyleColor(ImGuiCol.Button, enabled ? Gold : Surface);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, enabled ? GoldHover : SurfaceHover);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, enabled ? GoldPressed : Border);
        ImGui.PushStyleColor(ImGuiCol.Text, enabled ? Background : Text);
        var clicked = ImGui.Button($"{(enabled ? "ON" : "OFF")}##{id}", new Vector2(98, 33));
        ImGui.PopStyleColor(4);
        return clicked;
    }

    private static void ColoredWrapped(Vector4 color, string message)
    {
        ImGui.PushStyleColor(ImGuiCol.Text, color);
        ImGui.TextWrapped(message);
        ImGui.PopStyleColor();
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
