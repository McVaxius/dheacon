using Dalamud.Game.Command;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.IoC;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dheacon.Services;
using Dheacon.Windows;
using Dheacon.Ui;

namespace Dheacon;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
    [PluginService] internal static IDtrBar DtrBar { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;
    [PluginService] internal static ITextureProvider TextureProvider { get; private set; } = null!;

    internal AethertekUI.MaterialTitlebarStatus? TitlebarStatus
    {
        get
        {
            if (!Configuration.UiShowTitlebarStatus) return null;
            var state = UiText.T(SpeechQueueService.IsBusy ? "Busy" : Configuration.PluginEnabled ? "Idle" : "Off");
            var queued = UiText.F("{0} queued", SpeechQueueService.PendingCount);
            var concise = state + " \u00b7 " + queued;
            var details = state + " \u00b7 " + PresetService.ActivePreset.Name + " \u00b7 " + queued;
            var tooltip = details + "\n" + UiText.T(SpeechQueueService.LastStatus);
            return new(Configuration.UiDetailedTitlebarStatus ? details : concise, concise, tooltip);
        }
    }

    public Configuration Configuration { get; }
    public AetheryteTriggerService AetheryteTriggerService { get; }
    public AudioPlaybackService AudioPlaybackService { get; }
    public DheaconPresetService PresetService { get; }
    public CommentaryLinePackService CommentaryLinePackService { get; }
    public PiperVoiceCatalogService PiperVoiceCatalogService { get; }
    public SpokenTextAdapterService SpokenTextAdapterService { get; }
    public SpeechCacheService SpeechCacheService { get; }
    public SpeechQueueService SpeechQueueService { get; }
    public CommentaryTriggerService CommentaryTriggerService { get; }
    public BgmProbeService BgmProbeService { get; }
    public KranglerImaginaryFrenIpcClient KranglerImaginaryFrenIpcClient { get; }
    public WindowSystem WindowSystem { get; } = new(PluginInfo.InternalName);
    internal DheaconAppearance Appearance { get; }
    private readonly MainWindow mainWindow;
    private readonly ConfigWindow configWindow;
    private readonly MiniWindow miniWindow;
    private IDtrBarEntry? dtrEntry;
    private long lastMiniAutoOpenSpeechSequence;

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        MigrateConfiguration();
        PresetService = new DheaconPresetService(PluginInterface, Log, Configuration);
        AudioPlaybackService = new AudioPlaybackService(Log, Configuration);
        CommentaryLinePackService = new CommentaryLinePackService(Log, PresetService);
        PiperVoiceCatalogService = new PiperVoiceCatalogService(Log, Configuration);
        EnsureDefaultPiperVoiceSelection();
        SpokenTextAdapterService = new SpokenTextAdapterService(Log);
        SpeechCacheService = new SpeechCacheService(Log, Configuration, PiperVoiceCatalogService, SpokenTextAdapterService);
        SpeechQueueService = new SpeechQueueService(Log, SpeechCacheService, AudioPlaybackService);
        BgmProbeService = new BgmProbeService(Log);
        KranglerImaginaryFrenIpcClient = new KranglerImaginaryFrenIpcClient(PluginInterface, Log, Configuration, PresetService);
        CommentaryTriggerService = new CommentaryTriggerService(
            ClientState,
            PlayerState,
            Condition,
            DataManager,
            Log,
            Configuration,
            CommentaryLinePackService,
            SpeechQueueService,
            BgmProbeService);
        AetheryteTriggerService = new AetheryteTriggerService(ClientState, Condition, Log, Configuration, OnTriggeredAreaTransition);
        Appearance = new DheaconAppearance(this);
        mainWindow = new MainWindow(this);
        configWindow = new ConfigWindow(this);
        miniWindow = new MiniWindow(this);
        WindowSystem.AddWindow(mainWindow);
        WindowSystem.AddWindow(configWindow);
        WindowSystem.AddWindow(miniWindow);
        if (Configuration.NeedsSetupWizard)
            configWindow.OpenQuickSetup();
        lastMiniAutoOpenSpeechSequence = SpeechQueueService.SpeechSequence;
        CommandManager.AddHandler(PluginInfo.Command, new CommandInfo(OnCommand) { HelpMessage = $"Open {PluginInfo.DisplayName}. Use {PluginInfo.Command} config, mini, fren, preset <name>, mode dheacon|roe, say, voices, piperpreview, clearcache, on, or off." });
        PluginInterface.UiBuilder.Draw += DrawUi;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUi;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
        Framework.Update += OnFrameworkUpdate;
        SetupDtrBar();
        UpdateDtrBar();
        Log.Information("[Dheacon] Plugin loaded.");
    }

    public void Dispose()
    {
        AetheryteTriggerService.Dispose();
        CommentaryTriggerService.Dispose();
        KranglerImaginaryFrenIpcClient.Dispose();
        SpeechQueueService.Dispose();
        PiperVoiceCatalogService.Dispose();
        Framework.Update -= OnFrameworkUpdate;
        PluginInterface.UiBuilder.Draw -= DrawUi;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleConfigUi;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        CommandManager.RemoveHandler(PluginInfo.Command);
        WindowSystem.RemoveAllWindows();
        Appearance.Dispose();
        dtrEntry?.Remove();
    }

    private void DrawUi() => Appearance.Draw(WindowSystem);

    public void ToggleMainUi() => mainWindow.Toggle();
    public void ToggleConfigUi() => configWindow.Toggle();
    public void ToggleMiniUi() => miniWindow.Toggle();

    public void SetPluginEnabledFromUi(bool enabled)
    {
        Configuration.PluginEnabled = enabled;
        Configuration.Save();
        UpdateDtrBar();
        KranglerImaginaryFrenIpcClient.ReconcileNow();
    }

    public void PrintStatus(string m) => ChatGui.Print($"[{PluginInfo.DisplayName}] {m}");

    private void OnCommand(string command, string arguments)
    {
        if (Appearance.TryApplyCommand(arguments)) return;
        var trimmed = arguments.Trim();
        if (trimmed.Equals("dtron", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("dtroff", StringComparison.OrdinalIgnoreCase))
        {
            Configuration.DtrBarEnabled = trimmed.Equals("dtron", StringComparison.OrdinalIgnoreCase);
            Configuration.Save();
            UpdateDtrBar();
            return;
        }
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            ToggleMainUi();
            return;
        }

        var parts = trimmed.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var verb = parts[0];
        var rest = parts.Length > 1 ? parts[1] : string.Empty;

        if (verb.Equals("config", StringComparison.OrdinalIgnoreCase))
        {
            ToggleConfigUi();
            return;
        }

        if (verb.Equals("mini", StringComparison.OrdinalIgnoreCase))
        {
            ToggleMiniUi();
            PrintStatus(miniWindow.IsOpen ? "Mini window opened." : "Mini window closed.");
            return;
        }

        if (verb.Equals("on", StringComparison.OrdinalIgnoreCase))
        {
            Configuration.PluginEnabled = true;
            Configuration.Save();
            UpdateDtrBar();
            KranglerImaginaryFrenIpcClient.ReconcileNow();
            PrintStatus("Enabled.");
            return;
        }

        if (verb.Equals("off", StringComparison.OrdinalIgnoreCase))
        {
            Configuration.PluginEnabled = false;
            Configuration.Save();
            UpdateDtrBar();
            KranglerImaginaryFrenIpcClient.ReconcileNow();
            PrintStatus("Disabled.");
            return;
        }

        if (verb.Equals("mode", StringComparison.OrdinalIgnoreCase))
        {
            SetMode(rest);
            return;
        }

        if (verb.Equals("preset", StringComparison.OrdinalIgnoreCase))
        {
            SetPreset(rest);
            return;
        }

        if (verb.Equals("fren", StringComparison.OrdinalIgnoreCase))
        {
            PrintFrenDiagnostics();
            return;
        }

        if (verb.Equals("say", StringComparison.OrdinalIgnoreCase))
        {
            var queued = CommentaryTriggerService.SpeakManual(rest);
            PrintStatus(queued ? "Speech queued." : CommentaryTriggerService.LastDecision);
            return;
        }

        if (verb.Equals("voices", StringComparison.OrdinalIgnoreCase))
        {
            PrintVoiceDiagnostics();
            return;
        }

        if (verb.Equals("piperpreview", StringComparison.OrdinalIgnoreCase) ||
            verb.Equals("previewpiper", StringComparison.OrdinalIgnoreCase))
        {
            PrintPiperPreview(rest);
            return;
        }

        if (verb.Equals("pipercatalog", StringComparison.OrdinalIgnoreCase))
        {
            _ = RefreshPiperCatalogToChatAsync();
            return;
        }

        if (verb.Equals("clearcache", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var deleted = SpeechCacheService.ClearCache();
                PrintStatus($"Cleared {deleted} cached speech WAV file(s).");
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "[Dheacon] Failed to clear TTS cache.");
                PrintStatus($"Failed to clear cache: {ex.Message}");
            }

            return;
        }

        ToggleMainUi();
    }

    private void MigrateConfiguration()
    {
        var changed = Configuration.ApplyCompactDefaults();

        if (Configuration.Version < 4)
        {
            Configuration.TtsBackend = TtsBackend.LegacySapi;
            changed = true;
        }

        if (Configuration.Version < 5)
        {
#pragma warning disable CS0618
            Configuration.TtsPiperTextAdapterEnabled = Configuration.TtsPiperSwedishAccentAdapterEnabled;
#pragma warning restore CS0618
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(Configuration.TtsPiperTextAdapterId))
        {
            Configuration.TtsPiperTextAdapterId = SpokenTextAdapterService.DefaultAdapterId;
            changed = true;
        }

        if (Configuration.TtsBackend == TtsBackend.PiperLocal &&
            string.IsNullOrWhiteSpace(Configuration.TtsPiperVoiceId))
        {
            Configuration.TtsPiperVoiceId = Configuration.DefaultPiperVoiceId;
            changed = true;
        }

        var clampedChance = Math.Clamp(Configuration.ReadingRoegadynTriggerChancePercent, 0, 100);
        if (Configuration.ReadingRoegadynTriggerChancePercent != clampedChance)
        {
            Configuration.ReadingRoegadynTriggerChancePercent = clampedChance;
            changed = true;
        }

        var clampedExpandedCooldown = Math.Max(0, Configuration.ExpandedEventCooldownSeconds);
        if (Configuration.ExpandedEventCooldownSeconds != clampedExpandedCooldown)
        {
            Configuration.ExpandedEventCooldownSeconds = clampedExpandedCooldown;
            changed = true;
        }

        if (Configuration.Version < 7)
        {
            Configuration.TtsPiperLengthScale = 1.0d;
            Configuration.TtsPiperSentenceSilence = 0.2d;
            changed = true;
        }

        if (Configuration.Version < 8)
        {
            Configuration.TtsPiperPitchShiftSemitones = 0.0d;
            changed = true;
        }

        if (Configuration.Version < 9)
        {
            if (Math.Abs(Configuration.TtsPiperPitchShiftSemitones) < 0.0001d)
                Configuration.TtsPiperPitchShiftSemitones = -3.8d;

            if (string.IsNullOrWhiteSpace(Configuration.ActivePresetId))
            {
                Configuration.ActivePresetId = Configuration.CommentaryMode == CommentaryMode.Dheacon
                    ? DheaconPresetIds.Dheacon
                    : DheaconPresetIds.ReadingRoegadyn;
            }

            changed = true;
        }

        if (Configuration.Version < 10 && IsUnchangedLegacyTtsDefault())
        {
            Configuration.TtsBackend = TtsBackend.PiperLocal;
            changed = true;
        }

        if (Configuration.Version < 11)
        {
            Configuration.MiniAutoOpenOnSpeech = false;
            changed = true;
        }

        if (Configuration.MigrateSetupWizardState())
            changed = true;

        var clampedPiperLengthScale = Math.Clamp(Configuration.TtsPiperLengthScale, 0.5d, 2.0d);
        if (Math.Abs(Configuration.TtsPiperLengthScale - clampedPiperLengthScale) > 0.0001d)
        {
            Configuration.TtsPiperLengthScale = clampedPiperLengthScale;
            changed = true;
        }

        var clampedPiperSentenceSilence = Math.Clamp(Configuration.TtsPiperSentenceSilence, 0.0d, 5.0d);
        if (Math.Abs(Configuration.TtsPiperSentenceSilence - clampedPiperSentenceSilence) > 0.0001d)
        {
            Configuration.TtsPiperSentenceSilence = clampedPiperSentenceSilence;
            changed = true;
        }

        var clampedPiperPitchShift = Math.Clamp(Configuration.TtsPiperPitchShiftSemitones, -12.0d, 12.0d);
        if (Math.Abs(Configuration.TtsPiperPitchShiftSemitones - clampedPiperPitchShift) > 0.0001d)
        {
            Configuration.TtsPiperPitchShiftSemitones = clampedPiperPitchShift;
            changed = true;
        }

        if (Configuration.Version != Configuration.CurrentVersion)
        {
            Configuration.Version = Configuration.CurrentVersion;
            changed = true;
        }

        if (changed)
            Configuration.Save();
    }

    private bool IsUnchangedLegacyTtsDefault()
        => Configuration.TtsBackend == TtsBackend.LegacySapi &&
           string.IsNullOrWhiteSpace(Configuration.TtsVoiceName) &&
           string.IsNullOrWhiteSpace(Configuration.TtsModernVoiceId) &&
           Configuration.TtsRate == 0 &&
           Configuration.TtsVolume == 100 &&
           Math.Abs(Configuration.TtsPitch - 0.75d) < 0.0001d &&
           Configuration.TtsOutputGainPercent == 200;

    private void EnsureDefaultPiperVoiceSelection()
    {
        if (Configuration.TtsBackend != TtsBackend.PiperLocal)
            return;

        if (string.IsNullOrWhiteSpace(Configuration.TtsPiperVoiceId))
        {
            Configuration.TtsPiperVoiceId = PiperVoiceCatalogService.RecommendedVoiceCatalogId;
            Configuration.Save();
        }

        if (PiperVoiceCatalogService.FindExactInstalledVoice(Configuration.TtsPiperVoiceId) != null)
            return;

        if (!string.Equals(Configuration.TtsPiperVoiceId, PiperVoiceCatalogService.RecommendedVoiceCatalogId, StringComparison.OrdinalIgnoreCase))
        {
            Configuration.TtsPiperVoiceId = PiperVoiceCatalogService.RecommendedVoiceCatalogId;
            Configuration.Save();
        }

        _ = EnsureDefaultPiperVoiceInstalledAsync();
    }

    private async Task EnsureDefaultPiperVoiceInstalledAsync()
    {
        try
        {
            await PiperVoiceCatalogService.EnsureRecommendedVoiceInstalledAsync(switchBackendWhenReady: false, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "[Dheacon] Failed to install the default Arctic Piper voice.");
        }
    }

    private void SetupDtrBar()
    {
        dtrEntry = DtrBar.Get(PluginInfo.DisplayName);
        dtrEntry.OnClick = _ => { Configuration.PluginEnabled = !Configuration.PluginEnabled; Configuration.Save(); UpdateDtrBar(); };
    }

    public void UpdateDtrBar()
    {
        if (dtrEntry == null) return;
        dtrEntry.Shown = Configuration.DtrBarEnabled;
        if (!Configuration.DtrBarEnabled) return;
        var glyph = Configuration.PluginEnabled ? Configuration.DtrIconEnabled : Configuration.DtrIconDisabled;
        var status = Appearance.NativeEnglish ? (Configuration.PluginEnabled ? "On" : "Off") : Appearance.Label(Configuration.PluginEnabled ? "On" : "Off");
        dtrEntry.Text = Configuration.DtrBarMode switch
        {
            1 => new SeString(new TextPayload($"{glyph} DH")),
            2 => new SeString(new TextPayload(glyph)),
            _ => new SeString(new TextPayload("DH: " + status)),
        };
        var presetName = PresetService.ActivePreset.Name;
        dtrEntry.Tooltip = new SeString(new TextPayload(Appearance.NativeEnglish
            ? $"{PluginInfo.DisplayName} {status}. Preset: {presetName}. Click to toggle."
            : Appearance.Format("{0} {1}. Preset: {2}. Click to toggle.", PluginInfo.DisplayName, status, presetName)));
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        AetheryteTriggerService.Update();
        CommentaryTriggerService.Update();
        KranglerImaginaryFrenIpcClient.Update();
        UpdateMiniAutoOpen();
        UpdateDtrBar();
    }

    private void UpdateMiniAutoOpen()
    {
        var speechSequence = SpeechQueueService.SpeechSequence;

        if (!Configuration.MiniAutoOpenOnSpeech)
        {
            lastMiniAutoOpenSpeechSequence = speechSequence;
            return;
        }

        if (speechSequence <= 0 || speechSequence == lastMiniAutoOpenSpeechSequence)
            return;

        lastMiniAutoOpenSpeechSequence = speechSequence;
        miniWindow.IsOpen = true;
    }

    private void OnTriggeredAreaTransition(uint fromTerritory, uint toTerritory)
    {
        if (PresetService.ActivePreset.Mode == CommentaryMode.Dheacon)
        {
            AudioPlaybackService.PlayAlert();
            PrintStatus($"Alert triggered for territory change {fromTerritory} -> {toTerritory}.");
            return;
        }

        CommentaryTriggerService.TriggerTerritoryChange(fromTerritory, toTerritory);
        PrintStatus(CommentaryTriggerService.LastDecision);
    }

    private void SetMode(string requestedMode)
    {
        if (requestedMode.Equals("dheacon", StringComparison.OrdinalIgnoreCase))
        {
            PresetService.SetActivePreset(DheaconPresetIds.Dheacon, out _);
            UpdateDtrBar();
            KranglerImaginaryFrenIpcClient.ReconcileNow();
            PrintStatus("Mode set to Dheacon.");
            return;
        }

        if (requestedMode.Equals("roe", StringComparison.OrdinalIgnoreCase) ||
            requestedMode.Equals("roegadyn", StringComparison.OrdinalIgnoreCase) ||
            requestedMode.Equals("reading", StringComparison.OrdinalIgnoreCase) ||
            requestedMode.Equals("readingroegadyn", StringComparison.OrdinalIgnoreCase))
        {
            PresetService.SetActivePreset(DheaconPresetIds.ReadingRoegadyn, out _);
            UpdateDtrBar();
            KranglerImaginaryFrenIpcClient.ReconcileNow();
            PrintStatus("Mode set to Reading Roegadyn.");
            return;
        }

        PrintStatus($"Unknown mode '{requestedMode}'. Use: {PluginInfo.Command} mode dheacon or {PluginInfo.Command} mode roe.");
    }

    private void SetPreset(string requestedPreset)
    {
        if (string.IsNullOrWhiteSpace(requestedPreset))
        {
            PrintStatus("Available presets: " + string.Join(", ", PresetService.Presets.Select(preset => preset.Name)));
            return;
        }

        if (PresetService.SetActivePreset(requestedPreset, out var message))
        {
            UpdateDtrBar();
            KranglerImaginaryFrenIpcClient.ReconcileNow();
            PrintStatus(message);
            return;
        }

        PrintStatus(message);
    }

    private void PrintFrenDiagnostics()
    {
        var activePreset = PresetService.ActivePreset;
        var fren = activePreset.ImaginaryFren;
        var presetFrenEnabled = fren?.Enabled == true;
        var requestedName = fren?.Name ?? KranglerImaginaryFrenPreset.DefaultName;
        var requestedKey = fren?.PresetKey ?? KranglerImaginaryFrenPreset.DefaultPresetKey;
        var requestedEnabled = Configuration.PluginEnabled && presetFrenEnabled;

        PrintStatus($"Fren diagnostics: Dheacon enabled={Configuration.PluginEnabled}, active preset='{activePreset.Name}', mode={activePreset.Mode}.");
        PrintStatus($"Preset Fren: enabled={presetFrenEnabled}, requested={requestedEnabled}, name='{requestedName}', key='{requestedKey}'.");
        PrintStatus($"Last Krangler IPC: requested={KranglerImaginaryFrenIpcClient.LastRequestEnabled}, spawned={KranglerImaginaryFrenIpcClient.LastResponseSpawned}, name='{KranglerImaginaryFrenIpcClient.LastRequestName}', key='{KranglerImaginaryFrenIpcClient.LastRequestPresetKey}'. {KranglerImaginaryFrenIpcClient.LastStatus}");

        if (!string.IsNullOrWhiteSpace(KranglerImaginaryFrenIpcClient.LastError))
            PrintStatus("Last Krangler IPC warning: " + KranglerImaginaryFrenIpcClient.LastError);
    }

    private void PrintVoiceDiagnostics()
    {
        SpeechCacheService.RefreshInstalledVoices();
        PrintVoiceDiagnostics(TtsBackend.ModernWindows);
        PrintVoiceDiagnostics(TtsBackend.LegacySapi);
        PrintVoiceDiagnostics(TtsBackend.PiperLocal);
        PrintStatus($"Piper catalog entries: {PiperVoiceCatalogService.GetCatalogEntries().Count}. {PiperVoiceCatalogService.LastStatus}");
        PrintStatus("Piper runtime: " + PiperVoiceCatalogService.RefreshRuntimeStatus());
        PrintStatus($"Piper settings: speed {Configuration.TtsPiperLengthScale:F2}, sentence pause {Configuration.TtsPiperSentenceSilence:F2}s, pitch {FormatPiperSemitones(Configuration.TtsPiperPitchShiftSemitones)} st, gain {Configuration.TtsOutputGainPercent}%.");
        PrintStatus($"Last Piper pitch shift: {SpeechCacheService.LastPiperPitchShiftStatus} Applied: {SpeechCacheService.LastPiperPitchShiftApplied}. Semitones: {FormatPiperSemitones(SpeechCacheService.LastPiperPitchShiftSemitones)} st.");

        if (!string.IsNullOrWhiteSpace(SpeechCacheService.LastError))
            PrintStatus("Speech warning: " + SpeechCacheService.LastError);
    }

    private void PrintVoiceDiagnostics(TtsBackend backend)
    {
        var voices = SpeechCacheService.GetInstalledVoices(backend);
        PrintStatus($"{backend} voices detected: {voices.Count}.");

        foreach (var voice in voices.Take(80))
            PrintStatus($"- {voice.Label}");

        if (voices.Count > 80)
            PrintStatus($"...and {voices.Count - 80} more {backend} voice(s).");
    }

    private void PrintPiperPreview(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            text = "Reading Roegadyn reports FFXIV BGM 85 near Limsa Lominsa for Aelwyn Frost.";

        var preview = SpeechCacheService.PreviewPiperText(text);
        PrintStatus("Piper preview original: " + preview.Original);
        PrintStatus("Piper preview adapted: " + preview.Adapted);
    }

    private static string FormatPiperSemitones(double semitones)
        => semitones.ToString("+0.0;-0.0;0.0");

    private async Task RefreshPiperCatalogToChatAsync()
    {
        try
        {
            await PiperVoiceCatalogService.RefreshCatalogAsync(CancellationToken.None).ConfigureAwait(false);
            PrintStatus(PiperVoiceCatalogService.LastStatus);
        }
        catch (Exception ex)
        {
            PrintStatus("Piper catalog refresh failed: " + ex.Message);
        }
    }
}
