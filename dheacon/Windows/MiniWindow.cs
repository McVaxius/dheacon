using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Windowing;
using AethertekUI;
using AethertekUI.Dalamud;
using Dheacon.Ui;

namespace Dheacon.Windows;

public sealed class MiniWindow : Window, IDisposable
{
    private readonly MaterialWindowMotion windowMotion = new();
    private readonly MaterialWindowLock movementLock = new();
    private readonly AethertekUI.MaterialWindowOpacity windowOpacity = new();
    private readonly Plugin plugin;
    private Vector2 contentFramePadding;
    private ImGuiDir menuButtonPosition;
    private bool hostGeometryPushed;
    private static string MiniTitle => DheaconPresentation.Compact ? UiText.T("Dheacon Mini — speech monitor") : "";

    public MiniWindow(Plugin plugin) : base($"{PluginInfo.DisplayName} Mini##Mini")
    {
        this.plugin = plugin;
        Flags |= ImGuiWindowFlags.HorizontalScrollbar;
        Size = new Vector2(426, 153);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(320f, 120f),
            MaximumSize = new Vector2(720f, 360f),
        };
        TitleBarButtons.Add(new()
        {
            Icon = FontAwesomeIcon.WindowMaximize, Priority = 0, IconOffset = new(2, 1),
            Click = button => { if (button == ImGuiMouseButton.Left) plugin.ToggleMainUi(); },
            ShowTooltip = () => MaterialText.SetTooltip(UiText.T("Dheacon — main (speech settings)")),
        });
        TitleBarButtons.Add(new()
        {
            Icon = FontAwesomeIcon.Cog, Priority = -10, IconOffset = new(2, 1),
            Click = button => { if (button == ImGuiMouseButton.Left) plugin.ToggleConfigUi(); },
            ShowTooltip = () => MaterialText.SetTooltip(UiText.T("Settings")),
        });
        TitleBarButtons.Add(new()
        {
            Icon = FontAwesomeIcon.PowerOff, Priority = -20, IconOffset = new(2, 1),
            Click = button => { if (button == ImGuiMouseButton.Left) plugin.SetPluginEnabledFromUi(!plugin.Configuration.PluginEnabled); },
            ShowTooltip = () => MaterialText.SetTooltip(UiText.T("Enabled") + "\n" + UiText.T(plugin.Configuration.PluginEnabled ? "On" : "Off")),
        });
    }

    public void Dispose() { }

    public override void PreDraw()
    {
        var style = ImGui.GetStyle(); var scale = MaterialTheme.Metrics.Scale;
        contentFramePadding = style.FramePadding; menuButtonPosition = style.WindowMenuButtonPosition;
        hostGeometryPushed = plugin.Configuration.UiStylingEnabled;
        if (hostGeometryPushed)
        {
            style.WindowMenuButtonPosition = ImGuiDir.Right;
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(14, 10) * scale);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(contentFramePadding.X, Math.Max(0, ((DheaconPresentation.Compact ? 30 : 33) * scale - ImGui.GetFontSize()) * .5f)));
        }
        UiGui.ReserveTitleSpace(this, MiniTitle, 320);
        windowMotion.Prepare(this, reducedMotion: !plugin.Configuration.UiStylingEnabled, roundedCorners: plugin.Configuration.UiStylingEnabled);
        movementLock.Apply(this, plugin.Configuration.UiWindowsLocked);
    }

    public override void PostDraw()
    {
        movementLock.Restore(this);
        windowMotion.Restore(this);
        UiGui.PaintTitleWithImageAndStatus(this, MiniTitle, status: plugin.TitlebarStatus);
        plugin.Appearance.PrepareBackgroundOpacity(windowOpacity, WindowName);
        plugin.Appearance.DrawAppearanceTitleBarPopups(this);
        plugin.Appearance.ApplyWindowOpacity(windowOpacity, WindowName);
        if (hostGeometryPushed)
        {
            ImGui.PopStyleVar(2);
            ImGui.GetStyle().WindowMenuButtonPosition = menuButtonPosition;
            hostGeometryPushed = false;
        }
    }

    public override void Draw()
    {
        plugin.Appearance.PrepareBackgroundOpacity(windowOpacity, WindowName, ImGui.IsWindowAppearing());
        MaterialSkin.Backdrop();
        using var structuralBackgrounds = MaterialSkin.StructuralBackgroundStyle();
        windowMotion.DrawChrome();
        var scale = MaterialTheme.Metrics.Scale;
        using var style = new MaterialStyleScope();
        style.Style(ImGuiStyleVar.FramePadding, contentFramePadding);
        style.Style(ImGuiStyleVar.ItemSpacing, new Vector2(8, 8) * scale);
        var name = plugin.PresetService.ActivePreset.Name;
        DheaconPresentation.Inset(28, width =>
        {
            var labelWidth = MaterialText.Measure(UiText.T("Active preset")).X;
            float nameWidth;
            using (UiText.Font(UiFontRole.BodyStrong)) nameWidth = MaterialText.Measure(name).X;
            var inline = labelWidth + ImGui.GetStyle().ItemSpacing.X + nameWidth <= width;
            DheaconPresentation.DimText(UiText.T("Active preset"));
            if (inline) ImGui.SameLine();
            using (UiText.Font(UiFontRole.BodyStrong)) MaterialText.Text(name);
        });
        DheaconPresentation.Inset(62, _ =>
        {
            DheaconPresentation.DimText(UiText.T("Last speech"));
            var speech = plugin.SpeechQueueService;
            var text = string.IsNullOrWhiteSpace(speech.CurrentText) ? speech.LastText : speech.CurrentText;
            if (string.IsNullOrWhiteSpace(text)) UiGui.TextDisabled("No speech yet.");
            else MaterialText.Text(text);
        });
    }
}
