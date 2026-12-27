using System.Diagnostics;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Windowing;
using AethertekUI;
using AethertekUI.Dalamud;
using Dheacon.Ui;

namespace Dheacon.Windows;

public sealed class MainWindow : Window, IDisposable
{
    private readonly MaterialWindowMotion windowMotion = new();
    private readonly MaterialWindowLock movementLock = new();
    private readonly AethertekUI.MaterialWindowOpacity windowOpacity = new();
    private static readonly TimeSpan StatusRenderWarningInterval = TimeSpan.FromSeconds(10);

    private readonly Plugin plugin;
    private DateTime lastStatusRenderWarningUtc = DateTime.MinValue;
    private Vector2 contentFramePadding;
    private ImGuiDir menuButtonPosition;
    private bool hostGeometryPushed;
    private static string MainTitle => UiText.T("Dheacon — main (speech settings)") + " v" + (typeof(Plugin).Assembly.GetName().Version?.ToString() ?? "0.0.0.0");

    public MainWindow(Plugin plugin) : base($"{PluginInfo.DisplayName}##Main")
    {
        this.plugin = plugin;
        Flags |= ImGuiWindowFlags.HorizontalScrollbar;
        Size = new Vector2(740, 446);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(560f, 430f), MaximumSize = new Vector2(1400f, 1200f) };
        TitleBarButtons.Add(new()
        {
            Icon = FontAwesomeIcon.Cog, Priority = 0, IconOffset = new(2, 1),
            Click = button => { if (button == ImGuiMouseButton.Left) plugin.ToggleConfigUi(); },
            ShowTooltip = () => MaterialText.SetTooltip(UiText.T("Settings")),
        });
        TitleBarButtons.Add(new()
        {
            Icon = FontAwesomeIcon.WindowMinimize, Priority = -10, IconOffset = new(2, 1),
            Click = button => { if (button == ImGuiMouseButton.Left) plugin.ToggleMiniUi(); },
            ShowTooltip = () => MaterialText.SetTooltip(UiText.T("Mini Window")),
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
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, (DheaconPresentation.Compact ? new Vector2(12, 8) : new Vector2(14, 9)) * scale);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(contentFramePadding.X, Math.Max(0, ((DheaconPresentation.Compact ? 30 : 33) * scale - ImGui.GetFontSize()) * .5f)));
        }
        UiGui.ReserveTitleSpace(this, MainTitle, 560);
        windowMotion.Prepare(this, reducedMotion: !plugin.Configuration.UiStylingEnabled, roundedCorners: plugin.Configuration.UiStylingEnabled);
        movementLock.Apply(this, plugin.Configuration.UiWindowsLocked);
    }

    public override void PostDraw()
    {
        movementLock.Restore(this);
        windowMotion.Restore(this);
        UiGui.PaintTitleWithImageAndStatus(this, MainTitle, status: plugin.TitlebarStatus);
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
        using var bodyStyle = new MaterialStyleScope();
        bodyStyle.Style(ImGuiStyleVar.FramePadding, contentFramePadding);
        var scale = MaterialTheme.Metrics.Scale;
        var nativeWindow = ImGuiP.GetCurrentWindow();
        var width = Math.Min(ImGui.GetContentRegionAvail().X,
            nativeWindow.Size.X - 2 * ImGui.GetStyle().WindowPadding.X - nativeWindow.ScrollbarSizes.X);
        var start = ImGui.GetCursorScreenPos();
        var gap = DheaconPresentation.MainGap * scale;
        DrawToolbar(start.X + width);
        ImGui.Separator();

        var availableHeight = nativeWindow.InnerRect.Max.Y - ImGui.GetStyle().WindowPadding.Y
            - ImGui.GetCursorScreenPos().Y - nativeWindow.Scroll.Y;
        var sideBySide = width >= 620 * scale;
        var bodyHeight = sideBySide
            ? Math.Max(DheaconPresentation.MainBodyHeight * scale, availableHeight - (DheaconPresentation.StatusHeight * scale + gap))
            : DheaconPresentation.MainBodyHeight * scale;
        var presetWidth = sideBySide ? MathF.Floor(width * (262f / 712f)) : width;
        var root = ImGuiP.GetCurrentWindow().ID;
        DrawPresetList(new Vector2(presetWidth, sideBySide ? bodyHeight : 182 * scale));
        if (sideBySide) ImGui.SameLine(0, gap);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(12, 8) * scale);
        var speechPanelSize = new Vector2(sideBySide ? width - presetWidth - gap : width, bodyHeight);
        DheaconPresentation.Surface(ImGui.GetCursorScreenPos(), ImGui.GetCursorScreenPos() + speechPanelSize);
        using var speechPanelStyle = new MaterialStyleScope();
        speechPanelStyle.Color(ImGuiCol.ChildBg, Vector4.Zero);
        var speechPanelVisible = ImGui.BeginChild("##DheaconSpeechPanel", speechPanelSize, false, ImGuiWindowFlags.AlwaysUseWindowPadding);
        try
        {
            if (speechPanelVisible)
            {
                ImGuiP.PushOverrideID(root);
                try { DrawStatusSafely(plugin.PresetService.ActivePreset.Mode == CommentaryMode.Dheacon ? DrawDheaconStatus : DrawReadingRoegadynStatus); }
                finally { ImGui.PopID(); }
            }
        }
        finally { ImGui.EndChild(); ImGui.PopStyleVar(); }
        ImGui.SetCursorScreenPos(new Vector2(start.X, ImGui.GetItemRectMax().Y + gap));
        DrawStatusSafely(() => DrawStatusCards(width, root));
    }

    private void DrawToolbar(float right)
    {
        var configuration = plugin.Configuration;
        var scale = MaterialTheme.Metrics.Scale;
        using var dense = MaterialControls.Push(MaterialControlContext.Dense);
        using var controls = MaterialControls.Push(DheaconPresentation.Controls(DheaconPresentation.Compact ? 24 : 26) with { ItemSpacing = new Vector2(6, 5) * scale });
        var enabled = configuration.PluginEnabled;
        if (UiGui.Checkbox("Enabled", ref enabled)) plugin.SetPluginEnabledFromUi(enabled);
        UiGui.SameLineIfFits(UiGui.CheckboxWidth("DTR Bar"));
        var dtr = configuration.DtrBarEnabled;
        if (UiGui.Checkbox("DTR Bar", ref dtr))
        {
            configuration.DtrBarEnabled = dtr;
            configuration.Save();
            plugin.UpdateDtrBar();
        }
        UiGui.SameLineIfFits(UiGui.ButtonWidth("Settings"));
        if (UiGui.Button("Settings")) plugin.ToggleConfigUi();
        UiGui.SameLineIfFits(UiGui.ButtonWidth("Status to chat"));
        if (UiGui.Button("Status to chat")) plugin.PrintStatus(GetModeStatus());

        var supportWidth = UiGui.IconButtonWidth("Ko-fi");
        if (ImGui.GetItemRectMax().X + 6 * scale + supportWidth <= right)
        {
            ImGui.SameLine();
            ImGui.SetCursorScreenPos(new Vector2(right - supportWidth, ImGui.GetCursorScreenPos().Y));
        }
        if (UiGui.IconButton("Ko-fi", MaterialIcon.Heart))
            Process.Start(new ProcessStartInfo { FileName = PluginInfo.SupportUrl, UseShellExecute = true });
    }

    private void DrawPresetList(Vector2 size)
    {
        var origin = ImGui.GetCursorScreenPos(); var scale = MaterialTheme.Metrics.Scale;
        DheaconPresentation.Surface(origin, origin + size);
        ImGui.SetCursorScreenPos(origin + new Vector2(12, 7) * scale);
        Heading("Presets");
        var presets = plugin.PresetService.Presets.ToList();
        var active = plugin.PresetService.ActivePreset;
        // Keep the original child directly under Main, preserving its window and selectable roots.
        var insetTop = Math.Max(36, (ImGui.GetItemRectMax().Y - origin.Y) / scale + 5);
        ImGui.SetCursorScreenPos(origin + new Vector2(10, insetTop) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        var listStyle = new MaterialStyleScope();
        var material = MaterialTheme.Current.IsGlassmorphism || MaterialTheme.Current.IsSpatial || MaterialTheme.Current.IsCyberpunk;
        if (material)
        {
            listStyle.Color(ImGuiCol.ChildBg, Vector4.Zero);
            listStyle.Style(ImGuiStyleVar.ChildBorderSize, 0);
        }
        var childVisible = ImGui.BeginChild("##DheaconPresetListMain", size - new Vector2(20, insetTop + 10) * scale, true, ImGuiWindowFlags.HorizontalScrollbar);
        try
        {
            if (childVisible)
            {
            foreach (var preset in presets)
            {
                var selected = string.Equals(preset.Id, active.Id, StringComparison.OrdinalIgnoreCase);
                var suffix = preset.Protected ? "  [template]" : "  [user]";
                var raw = $"{preset.Name}{suffix}##MainPreset-{preset.Id}";
                var min = ImGui.GetCursorScreenPos();
                var height = (DheaconPresentation.Compact ? 38 : 40) * scale;
                var nameLabel = preset.Name;
                var description = UiText.T(preset.Protected ? "[template]" : "[user]") + "  " + preset.Description;
                var c = MaterialTheme.Current.Colors;
                var dl = ImGui.GetWindowDrawList();
                using var rowSpacing = new MaterialStyleScope();
                rowSpacing.Style(ImGuiStyleVar.ItemSpacing, new Vector2(ImGui.GetStyle().ItemSpacing.X, 5 * scale));
                const float nameScale = 13f / 16;
                const float descriptionScale = 11f / 16;
                Vector2 nameSize;
                using (UiText.Font(selected ? UiFontRole.BodyStrong : UiFontRole.Body)) nameSize = UiGui.ScaledTextSize(nameLabel, nameScale);
                var descriptionSize = UiGui.ScaledTextSize(description, descriptionScale);
                var descriptionY = Math.Max(21 * scale, 5 * scale + nameSize.Y);
                height = Math.Max(height, descriptionY + descriptionSize.Y + 4 * scale);
                var rowWidth = Math.Max(1, ImGui.GetContentRegionAvail().X);
                var end = min + new Vector2(rowWidth, height);
                if (material) MaterialSkin.PanelFrame(min, end, inset: true);
                else
                {
                    dl.AddRectFilled(min, end, MaterialCanvas.Color(c.SurfaceContainer), 5 * scale);
                    dl.AddRect(min, end, MaterialCanvas.Color(c.OutlineVariant), 5 * scale);
                }
                ImGui.PushStyleColor(ImGuiCol.Text, Vector4.Zero);
                var clicked = ImGui.Selectable(raw, selected, ImGuiSelectableFlags.None, new Vector2(rowWidth, height));
                ImGui.PopStyleColor();
                var max = ImGui.GetItemRectMax();
                dl.PushClipRect(min, new Vector2(end.X, max.Y), true);
                try
                {
                    if (selected) dl.AddRect(min, end, MaterialCanvas.Color(c.Primary), 5 * scale);
                    using (UiText.Font(selected ? UiFontRole.BodyStrong : UiFontRole.Body))
                        MaterialText.AddText(dl, ImGui.GetFont(), ImGui.GetFontSize() * nameScale, min + new Vector2(9, 5) * scale, MaterialCanvas.Color(c.OnSurface), nameLabel);
                    MaterialText.AddText(dl, ImGui.GetFont(), ImGui.GetFontSize() * descriptionScale, min + new Vector2(9 * scale, descriptionY), MaterialCanvas.Color(c.OnSurfaceVariant), description);
                }
                finally { dl.PopClipRect(); }
                if (ImGui.IsItemHovered()) MaterialText.SetTooltip(preset.Name + "\n" + preset.Description);
                if (clicked)
                {
                    plugin.PresetService.SetActivePreset(preset.Id, out var message); plugin.PrintStatus(message);
                    plugin.UpdateDtrBar(); plugin.KranglerImaginaryFrenIpcClient.ReconcileNow();
                }
            }
            }
        }
        finally { ImGui.EndChild(); listStyle.Dispose(); ImGui.PopStyleVar(); }
        ImGui.SetCursorScreenPos(origin); ImGui.Dummy(size);
    }

    private static void Heading(string label)
    {
        using var font = UiText.Font(UiFontRole.BodyStrong);
        if (MaterialTheme.Current.IsLcars) MaterialLcars.PanelHeading(UiText.T(label), 1);
        else if (MaterialTheme.Current.IsCyberpunk) MaterialSkin.Heading(UiText.T(label));
        else UiGui.TextWrapped(label);
    }

    private void DrawDheaconStatus()
    {
        Heading("Classic alert preset");
        ImGui.Separator();
        UiGui.TextWrapped("Dheacon mode uses the legacy packaged WAV only.");
        Field("Last transition decision", UiText.T(plugin.AetheryteTriggerService.LastDecision));
        Field("Alert sound path", plugin.AudioPlaybackService.GetResolvedAlertPath());
        Field("Last alert (UTC)", FormatUtc(plugin.AetheryteTriggerService.LastTriggeredAtUtc));
    }

    private void DrawReadingRoegadynStatus()
    {
        var scale = MaterialTheme.Metrics.Scale;
        var configuration = plugin.Configuration;
        var colors = MaterialTheme.Current.Colors;
        using var spacing = new MaterialStyleScope();
        spacing.Style(ImGuiStyleVar.ItemSpacing, new Vector2(8, 6) * scale);
        using var dense = MaterialControls.Push(MaterialControlContext.Dense);
        using var controls = MaterialControls.Push(DheaconPresentation.Controls(DheaconPresentation.Compact ? 24 : 26) with { ItemSpacing = new Vector2(6, 5) * scale });
        var right = ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X;
        ImGui.AlignTextToFramePadding();
        Heading("Spoken preset");
        var testWidth = UiGui.IconButtonWidth("Test speech");
        if (ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X + testWidth <= right)
        {
            ImGui.SameLine();
            ImGui.SetCursorScreenPos(new Vector2(right - testWidth, ImGui.GetCursorScreenPos().Y));
        }
        if (UiGui.IconButton("Test speech", MaterialIcon.Play))
        {
            var queued = plugin.CommentaryTriggerService.SpeakManual();
            plugin.PrintStatus(queued ? "Speech queued." : plugin.CommentaryTriggerService.LastDecision);
        }

        var speech = plugin.SpeechQueueService;
        var text = string.IsNullOrWhiteSpace(speech.CurrentText) ? speech.LastText : speech.CurrentText;
        var category = string.IsNullOrWhiteSpace(speech.CurrentCategory) ? speech.LastCategory : speech.CurrentCategory;
        var reason = string.IsNullOrWhiteSpace(speech.CurrentReason) ? speech.LastReason : speech.CurrentReason;
        var context = string.IsNullOrWhiteSpace(category + reason) ? UiText.T("None") : UiText.T(category) + " " + UiText.CommentaryReason(category, reason);
        var queue = UiText.T(speech.IsBusy ? "Busy" : "Idle") + " ? " + UiText.F("{0} pending", speech.PendingCount);
        DheaconPresentation.Inset(97, width =>
        {
            var edge = ImGui.GetCursorScreenPos().X + width;
            UiGui.TextColored(colors.OnSurfaceVariant, "Current text");
            var badgeWidth = MaterialText.Measure(queue).X + 2 * MaterialTheme.Metrics.Gap;
            if (ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X + badgeWidth <= edge)
            {
                ImGui.SameLine();
                ImGui.SetCursorScreenPos(new Vector2(edge - badgeWidth, ImGui.GetCursorScreenPos().Y));
            }
            MaterialStatus.Badge(queue, 5, colors.OnPrimaryContainer, colors.PrimaryContainer);
            using (UiText.Font(UiFontRole.BodyStrong))
                MaterialText.Text(string.IsNullOrWhiteSpace(text) ? UiText.T("Waiting") : text);
            var trigger = UiText.T("Trigger") + " ? " + UiText.T(plugin.CommentaryTriggerService.LastDecision);
            var detail = trigger + "     " + UiText.T("Speech context") + " ? " + context;
            DheaconPresentation.DimText(detail);
            if (!string.IsNullOrWhiteSpace(speech.LastError)) UiGui.TextWrapped(UiText.F("Queue error: {0}", speech.LastError));
        });

        var isPiper = configuration.TtsBackend == TtsBackend.PiperLocal;
        var backend = configuration.TtsBackend switch { TtsBackend.PiperLocal => "Piper local", TtsBackend.LegacySapi => "Legacy SAPI", _ => "Modern Windows" };
        var runtime = UiText.T(GetLastPiperRuntimeStatus());
        var voice = UiText.VoiceLabel(plugin.SpeechCacheService.GetSelectedVoiceLabel());
        DheaconPresentation.Inset(77, width =>
        {
            var backendStatus = isPiper ? UiText.T(backend) + " ? " + runtime : UiText.T(backend);
            var split = width >= 350 * scale ? Math.Min(177 * scale, width * .45f) : 0;
            var x = ImGui.GetCursorScreenPos().X;
            ImGui.BeginGroup();
            UiGui.TextColored(colors.OnSurfaceVariant, "Speech backend");
            using (UiText.Font(UiFontRole.BodyStrong))
            {
                ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + (split > 0 ? split - 8 * scale : width));
                try { MaterialText.Text(backendStatus); }
                finally { ImGui.PopTextWrapPos(); }
            }
            ImGui.EndGroup();
            if (split > 0)
            {
                ImGui.SameLine(0, 0);
                ImGui.SetCursorScreenPos(new Vector2(x + split, ImGui.GetCursorScreenPos().Y));
            }
            ImGui.BeginGroup();
            UiGui.TextColored(colors.OnSurfaceVariant, "Voice");
            using (UiText.Font(UiFontRole.BodyStrong)) MaterialText.Text(voice);
            ImGui.EndGroup();
            DheaconPresentation.DimText(isPiper
                ? UiText.F("Piper speed: {0:F2} ? Sentence pause: {1:F2}s ? Pitch: {2} st ? Playback gain: {3}%", configuration.TtsPiperLengthScale, configuration.TtsPiperSentenceSilence, FormatPiperSemitones(configuration.TtsPiperPitchShiftSemitones), configuration.TtsOutputGainPercent)
                : UiText.F("Pitch: {0:F2} ? Output gain: {1}%", configuration.TtsPitch, configuration.TtsOutputGainPercent));
        });
        if (isPiper && DrawPiperDetailsHeader())
        {
            UiGui.TextWrapped(UiText.F("Piper runtime: {0}", runtime));
            UiGui.TextWrapped(UiText.F("Last Piper pitch shift: {0}", UiText.T(plugin.SpeechCacheService.LastPiperPitchShiftStatus)));
        }
    }

    private static bool DrawPiperDetailsHeader()
    {
        const string label = "Piper runtime and last pitch shift";
        var caption = UiText.T(label);
        var drawing = ImGui.GetWindowDrawList();
        var firstVertex = drawing.VtxBuffer.Size;
        using var height = MaterialText.PushLineHeight(caption);
        var open = ImGui.CollapsingHeader(label);
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var text = min + new Vector2(ImGui.GetFontSize() + ImGui.GetStyle().FramePadding.X * 2, (max.Y - min.Y - MaterialText.Measure(caption).Y) * .5f);
        MaterialText.ReplaceNativeCaption(drawing, firstVertex, ImGui.GetFont(), label, min, max, text, caption, ImGui.GetColorU32(ImGuiCol.Text));
        if (ImGui.IsItemHovered()) MaterialText.SetTooltip(caption);
        return open;
    }

    private static void Field(string label, string value, string? hint = null, bool outlined = true)
    {
        var scale = MaterialTheme.Metrics.Scale; var c = MaterialTheme.Current.Colors;
        var originalScale = ImGuiP.GetCurrentWindow().FontWindowScale;
        ImGui.SetWindowFontScale(originalScale * (DheaconPresentation.Compact ? 1 : 18f / 16));
        try
        {
            float labelWidth;
            using (UiText.Font(UiFontRole.BodyStrong))
                labelWidth = Math.Max(160 * scale, new[] { "Speech backend", "Voice", "Trigger", "Queue", "Current text", "Speech context", label }.Max(key => MaterialText.Measure(UiText.T(key)).X) + 14 * scale);
            var side = ImGui.GetContentRegionAvail().X > labelWidth + 200 * scale;
            var start = ImGui.GetCursorScreenPos();
            using (UiText.Font(UiFontRole.BodyStrong)) UiGui.TextUnformatted(label);
            if (side) ImGui.SameLine(start.X - ImGui.GetWindowPos().X + labelWidth);
            var remaining = ImGui.GetContentRegionAvail().X;
            var min = ImGui.GetCursorScreenPos();
            var dl = ImGui.GetWindowDrawList(); dl.ChannelsSplit(2); dl.ChannelsSetCurrent(1);
            float bottom;
            try
            {
            var insetY = (DheaconPresentation.Compact ? 5 : 8) * scale;
            if (outlined) ImGui.SetCursorScreenPos(min + new Vector2(12 * scale, insetY));
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + Math.Max(40, remaining - (outlined ? 24 * scale : 0)));
            try { MaterialText.Text(value); } finally { ImGui.PopTextWrapPos(); }
            bottom = ImGui.GetItemRectMax().Y + (outlined ? insetY : 0);
            if (outlined)
            {
                dl.ChannelsSetCurrent(0);
                if (MaterialTheme.Current.IsGlassmorphism || MaterialTheme.Current.IsSpatial || MaterialTheme.Current.IsCyberpunk)
                    MaterialSkin.PanelFrame(min, new Vector2(min.X + remaining, bottom), inset: true);
                else
                {
                    dl.AddRectFilled(min, new Vector2(min.X + remaining, bottom), MaterialCanvas.Color(c.SurfaceContainerLowest), 4 * scale);
                    dl.AddRect(min, new Vector2(min.X + remaining, bottom), MaterialCanvas.Color(c.OutlineVariant), 4 * scale);
                }
            }
            }
            finally { dl.ChannelsMerge(); }
            ImGui.SetCursorScreenPos(new Vector2(side ? min.X : start.X, bottom + 6 * scale));
            if (hint is not null)
            {
                ImGui.SetWindowFontScale(originalScale * 14 / 16);
                UiGui.TextColored(c.OnSurfaceVariant, hint);
            }
            ImGui.SetCursorScreenPos(new Vector2(start.X, ImGui.GetCursorScreenPos().Y + (DheaconPresentation.Compact ? 5 : 10) * scale));
        }
        finally { ImGui.SetWindowFontScale(originalScale); }
    }

    private void DrawStatusCards(float width, uint root)
    {
        var scale = MaterialTheme.Metrics.Scale;
        var gap = 9 * scale;
        var cardHeight = DheaconPresentation.StatusHeight * scale;
        var columns = width >= 620 * scale;
        var size = new Vector2(columns ? (width - gap * 2) / 3 : width, cardHeight);
        var origin = ImGui.GetCursorScreenPos();
        DheaconPresentation.Surface(origin, origin + new Vector2(width, columns ? cardHeight : cardHeight * 3 + gap * 2));
        for (var divider = 1; divider < 3; divider++)
        {
            var start = columns ? origin + new Vector2(divider * (size.X + gap) - gap * .5f, 9 * scale)
                : origin + new Vector2(12 * scale, divider * (size.Y + gap) - gap * .5f);
            var end = columns ? new Vector2(start.X, origin.Y + size.Y - 9 * scale) : new Vector2(origin.X + width - 12 * scale, start.Y);
            ImGui.GetWindowDrawList().AddLine(start, end, MaterialCanvas.Color(MaterialTheme.Current.Colors.OutlineVariant));
        }

        StatusCard("Follower status", UiText.FollowerStatus(plugin.KranglerImaginaryFrenIpcClient.LastStatus),
            UiText.FollowerStatus(plugin.KranglerImaginaryFrenIpcClient.LastError), size, root);
        NextCard();
        var cache = plugin.SpeechCacheService;
        var cacheDetail = UiText.T(cache.LastStatus) + "\n" + plugin.Configuration.GetResolvedTtsCacheDirectory();
        if (!string.IsNullOrWhiteSpace(cache.LastError)) cacheDetail += "\n" + UiText.SpeechWarning(cache.LastError);
        var clearCache = plugin.PresetService.ActivePreset.Mode != CommentaryMode.Dheacon;
        StatusCard("Cache status", UiText.F("{0:F1} MB", cache.GetCacheSizeMegabytes()), cacheDetail, size, root, clearCache ? ClearCache : null);
        NextCard();
        StatusCard("BGM status", UiText.T(plugin.BgmProbeService.Status) + " ? " + UiText.F("Current BGM ID: {0}", plugin.BgmProbeService.CurrentBgmId), "", size, root);

        void NextCard()
        {
            if (columns) ImGui.SameLine(0, gap);
            else ImGui.SetCursorScreenPos(new Vector2(origin.X, ImGui.GetItemRectMax().Y + gap));
        }
    }

    private static void StatusCard(string title, string value, string detail, Vector2 size, uint root, Action? clearCache = null)
    {
        var scale = MaterialTheme.Metrics.Scale;
        using var style = new MaterialStyleScope();
        style.Color(ImGuiCol.ChildBg, Vector4.Zero);
        style.Style(ImGuiStyleVar.WindowPadding, new Vector2(10, 7) * scale);
        style.Style(ImGuiStyleVar.ItemSpacing, new Vector2(6, 2) * scale);
        var visible = ImGui.BeginChild("##Status-" + title, size, false, ImGuiWindowFlags.AlwaysUseWindowPadding);
        try
        {
            if (!visible) return;
            var start = ImGui.GetCursorScreenPos();
            var width = ImGui.GetContentRegionAvail().X;
            using var dense = MaterialControls.Push(MaterialControlContext.Dense);
            using var controls = MaterialControls.Push(DheaconPresentation.Controls(26));
            var buttonWidth = clearCache is null ? 0 : UiGui.ButtonWidth("Clear cache");
            var wrap = buttonWidth <= width * .58f && buttonWidth > 0 ? width - buttonWidth - 8 * scale : width;
            ImGui.BeginGroup();
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + wrap);
            try
            {
                MaterialText.TextColored(MaterialTheme.Current.Colors.OnSurfaceVariant, UiText.T(title));
                using (UiText.Font(UiFontRole.BodyStrong)) MaterialText.Text(value);
            }
            finally { ImGui.PopTextWrapPos(); }
            ImGui.EndGroup();
            if (!string.IsNullOrWhiteSpace(detail) && ImGui.IsItemHovered()) MaterialText.SetTooltip(detail);
            if (clearCache is null) return;
            if (wrap < width)
            {
                ImGui.SameLine(0, 0);
                ImGui.SetCursorScreenPos(start + new Vector2(width - buttonWidth, 5 * scale));
            }
            ImGuiP.PushOverrideID(root);
            try
            {
                if (UiGui.Button("Clear cache")) clearCache();
            }
            finally { ImGui.PopID(); }
        }
        finally { ImGui.EndChild(); }
    }

    private void ClearCache()
    {
        try
        {
            var count = plugin.SpeechCacheService.ClearCache();
            plugin.PrintStatus($"Cleared {count} cached speech WAV file(s).");
        }
        catch (Exception ex) { plugin.PrintStatus($"Failed to clear cache: {ex.Message}"); }
    }

    private void DrawStatusSafely(Action drawStatus)
    {
        try
        {
            drawStatus();
        }
        catch (Exception ex)
        {
            var now = DateTime.UtcNow;
            if (now - lastStatusRenderWarningUtc > StatusRenderWarningInterval)
            {
                lastStatusRenderWarningUtc = now;
                Plugin.Log.Warning(ex, "[Dheacon] Main window status rendering failed.");
            }

            UiGui.TextWrapped(UiText.F("Status temporarily unavailable: {0}", ex.Message));
        }
    }

    private string GetModeStatus()
        => plugin.PresetService.ActivePreset.Mode == CommentaryMode.Dheacon
            ? plugin.AetheryteTriggerService.LastDecision
            : plugin.CommentaryTriggerService.LastDecision;

    private string GetLastPiperRuntimeStatus()
        => string.IsNullOrWhiteSpace(plugin.Configuration.TtsPiperRuntimeStatus)
            ? "Piper runtime status has not been checked yet."
            : plugin.Configuration.TtsPiperRuntimeStatus;

    private static string FormatPiperSemitones(double semitones)
        => semitones.ToString("+0.0;-0.0;0.0", UiText.Current.Culture);

    private static string FormatUtc(DateTime value)
        => value == DateTime.MinValue ? UiText.T("Never") : value.ToString("g", UiText.Current.Culture);
}
