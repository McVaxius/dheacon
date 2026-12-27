2026-12-26 - 3.0.0.21 - Speech controls and Mini

- **Updated Main and Mini.** Speech status and playback controls are closer together, with a slim status layout in narrower windows.

## 2026-12-04 - DTR commands (3.0.0.19)

- **Added DTR commands.** Use `/dheacon dtron` or `/dheacon dtroff` to show or hide this plugin's server info bar entry.

2026-11-28 - 3.0.0.17 - On-demand interface resources

- Load window fonts and supported backdrop resources when a window needs them and release them when the last window closes.

2026-11-22 - 3.0.0.16 - Bundled UI fonts for Wine

- Load bundled UI fonts when opening plugin windows on Windows and Wine.

2026-11-12 - 3.0.0.15 - Highlight contrast

- Add a saved Highlight contrast control in Appearance and the Colour menu, defaulting to 50%, with translated captions and help.

2026-11-09 - 3.0.0.14 - Shared UI library update

- Update shared text controls and glass rendering to the reviewed AethertekUI 0.3.1 baseline.
- The shared-library rollout to other existing plugins is in progress.

2026-10-29 - 3.0.0.13 - Shared glass backgrounds and window controls

- Add actual glass Background rendering, Waves/Lights/Image choices, image browsing and runtime screenshot pause in Colour and Transparency. Preserve palettes, languages, opacity/fade and speech workflows.
- Add native/styled UI and movement/resize locks in Settings and native titles, with `/dheacon style`, `style on`, `style off`, `lock` and `unlock`. Existing ui, ui on and ui off arguments keep their window open/toggle routing.
- Include the shared renderer dependencies and Glasswork MIT notice. Host GPU and screenshot acceptance remain separate from local compilation.

2026-10-26 - 3.0.0.12 - Shared material appearance

- Add Glassmorphism, Spatial and Cyberpunk across Main, Mini, Settings, appearance popups and native controls while retaining Auto, Picker and LCARS.
- Retain independent palettes and resets, four LCARS colours, and Glass animation, speed and three editable wave colours in the existing appearance settings.
- Translate the new appearance controls in all fifteen languages and preserve speech, presets, protected Fren settings and native actions.

2026-10-23 - LCARS appearance (unreleased)

- Add LCARS after Auto and Picker through the existing global appearance owner, retaining saved RGB choices and all six Settings pages.
- Add segmented headers, framed preset/status cards, outlined actions and a dedicated regular/compact Mini view retaining Active preset, Last speech and the existing native title actions.
- Add original optional UI tones, muted by default, with one Settings/titlebar preference and consumer-owned playback. Keep speech, its volume and classic transition alerts independent.
- Translate eleven new captions across fifteen catalogs and pin the published compatible UI library in existing workflows. Keep version 3.0.0.10 and all voice/Piper behavior.

2026-10-20 - Independent UI colours

- Add Auto and Picker colour choices in the native Colour popup and Appearance settings. Auto preserves the existing theme; Picker saves independent Background, Controls and Text choices through the existing configuration.
- Retain picker colours when returning to Auto, existing language and opacity controls, and native window identities.

2026-10-13 - Current-game BGM detection

- Read playing BGM IDs through ClientStructs' BGMSystem binding, bounded by the available scenes and the existing 12-slot priority limit. Preserve two-second polling, ignored IDs, change detection and commentary cooldowns; unavailable data is checked again on later polls. Keep the release version unchanged.

2026-10-11 - Native titlebar status (I536)

- Show speech activity, queued count and the active preset in native main, mini and settings titles. Keep concise state and available numeric progress when detailed wording is off; hover retains full details.
- Add saved Show titlebar status and Detailed titlebar status controls in Appearance, both enabled by default. Preserve native window identities, geometry and title actions.
- Use the packaged plugin icon in settings and auxiliary titlebars. Translate the new controls and status labels in every supported language.

2026-10-11 - Appearance titlebar shortcuts (I532)

- Move Main's language, compact and transparency shortcuts into the native titlebar and add a colour palette shortcut. Other titled windows expose the same actions; retained Appearance settings and main-control visibility choices use the existing save path.
- Preserve existing title actions, window identities, geometry, complete-window opacity and release version. Popup ownership and collapsed-window actions remain subject to native and game verification.

2026-10-10 - Compact defaults and main appearance controls (I521)

- Apply Compact on once, with main Compact and Transparency controls hidden. Keep both controls and independent visibility choices in Appearance settings; preserve later choices, opacity, automation and unknown saved fields. Advance the release from 3.0.0.5 to 3.0.0.6.

2026-10-09 - Tight compact list grids (I503/I509)


- Apply adjacent rows and narrow column insets to the compact voice catalog, preserving complete voice details and its download/open actions.

2026-10-09 - Separate XA Slave log-tools shortcut (I512)

- Add Open XA Slave log tools beside the existing manual support exporter when XA Slave is loaded. The new action opens Utility > XA Mods only; preserve the Copy / ZIP button, its handler and cap warning. No automatic cleanup, provider loading or settings changes.

2026-10-09 - Manual Dalamud support log export (I506)

- Add Copy / ZIP Dalamud log and Open Export Folder to the existing settings/support interface. At 100 MiB or above, warn that logging may have stopped and recent activity may be missing; require another explicit click to export. Exports stay local and can be shared or removed manually. Preserve saved settings and release versions.

2026-10-08 - Compact header density correction (I503)

- Use a shorter native titlebar in compact mode and clamp its padding for larger fonts. Retain every control and action; game visual acceptance remains separate from source/build checks.

2026-10-08 - Dedicated Window appearance settings (I505)

- Move colour, language, compact mode and transparency controls into their own settings tab or sidebar page. Retain the existing controls, native IDs, saved preferences and actions; keep normal settings visible without an appearance block above them. Versions and client configuration are unchanged. Local build checks and game visual acceptance are recorded separately in the selected task checkpoint.

2026-10-08 - GitHub Actions shared-library repair

- Build against published AethertekUI main so current shared APIs are available. Retain repository-specific read-only SSH deploy keys, which do not expire, and disabled credential persistence. Publish library APIs before consumer changes.

# Changelog

## Unreleased - Hindi font availability and recovery

- Treat the Hindi language-menu caption as optional while retaining mandatory selected/English catalogue checks. Refresh the stable Hindi option's availability with the existing font generation; unavailable captions use disabled ASCII `Hindi (unavailable)` without blocking ordinary languages.
- Keep font-failure status readable in ASCII and offer an explicit Use English action for selected Hindi through the existing configuration save route. Retain atlas roles, merges, dimensions and native control IDs.
- Source integration is complete; compilation, native availability/recovery checks and Linux/Wine acceptance remain pending.

## Unreleased - Original plugin images and UI guidance

- Replace Main's drawn emblem with the existing embedded plugin icon and add original-colour images to Main/Mini titles, including collapsed windows. Retain existing body geometry, title text, native actions and saved window placement; borrowed host textures keep aspect ratio and a blank reservation while unavailable.
- Clarify shared appearance controls and this plugin's existing automation/setup ownership in the README.
- Source integration is complete; compilation, native image/title/control checks and game acceptance remain pending.

## Unreleased - Button sizing

- Use local Toolbar metrics for ordinary and icon buttons, growing for the active font and original icons with narrower side padding and retained native labels and actions.
- Current Debug/x64 compilation passes. Final actual-product native checks pass 9714 assertions across 32 focused scenes and 112 pointer activations, with integer exit 0 in all 2 routes. Coverage uses English/Hindi captions, original exercised font roles, both densities, 100/150 percent scale and enlarged text; game/GPU acceptance remains separate.

## Unreleased - Managed CJK font atlas

- Merge one bundled CJK face per font role, selecting the active language's regional forms. Set both managed atlas dimensions to 4096 on every rebuild; preserve font heights, required glyph ranges, symbol merges and host-language coverage.
- Current compilation and guarded production callback/rebuild checks pass, together with bounded native glyph checks for the checked text. Managed-host readiness, complete displayed glyph coverage, language/scale host rebuilds and game/GPU acceptance remain unverified.

## Unreleased - Native titlebar shortcuts

- Add Settings, Mini and Enabled shortcuts to Main, plus Main, Settings and Enabled to Mini. Share the retained enable action's configuration save, DTR update and Krangler follower reconciliation; keep the complete speech monitor and every body control.
- Reserve native buttons and translated titles before motion, including Mini's original larger painted heading. Preserve window identities, geometry, font roles and release version. The unchanged dheacon.bat passes Debug/x64 with zero warnings/errors.
- Focused English checks pass 197 consumer assertions plus shared native-cell checks, 64 installed-host pointer presses and 48 inert non-left callbacks across Main/Mini, both densities, 100%/150% scales and collapsed/expanded owners. Verify exact existing saves, DTR updates and follower reconciliation against supplied IPC responses, plus the actual retained Mini heading and title-button clearance. The 4096x4096 atlas completes within 60 seconds/768 MiB. Real speech, managed icon-font readiness, GPU and game acceptance remain separate.

## 2026-10-06 - Actions dependency revision

- Pin the existing AethertekUI checkout to published revision `6c193cf06ac67f954c549cafc2033ac0efdd630a`, which includes the Hindi text host required by this plugin. The preceding Actions run checked out the library before those APIs were published; local compilation alone did not establish runner compatibility.

## 2026-10-06 - Hindi text rendering

- Add all 724 Hindi UI and displayed service-message entries alongside the fourteen existing languages, preserving native identities, saved locale positions, original font roles and opaque preset/voice values. Use Windows text shaping for visible text, captions, hints and editable values; keep authored game-rendered DTR text in English for Hindi. The Debug x64 build passes without warnings or errors; the focused Footballer/Dheacon probe passes 6,614 assertions with exact current library/resource bytes. Game, GPU, managed-host and IME acceptance remain separate.

## 2026-10-06 - Window appearance and transparency

- Add Window appearance settings for colour, compact mode, UI language and independent main-header visibility. Persist complete-window transparency, normal opacity (100%), automatic unfocused fade (50% after 10 seconds), and the main transparency toggle using the existing configuration. Retain speech presets, voice settings, actions, fonts, native IDs and original chrome hooks across Main, Mini, Settings and font status. Translate new labels in all fourteen UI languages. The unchanged local launcher builds successfully with zero warnings and errors. Native appearance/persistence checks and game acceptance remain pending.

## 2026-10-05 - Rounded outer window chrome

- Adopt shared rounded chrome and native minimize in Main, Mini, Settings and font status, retaining existing style/menu hooks, native IDs, constraints, saved geometry and actions. Native and game verification remain pending.


## 2026-10-02 - Build and release repair

- Pin GitHub builds to SDK 10.0.201 and pass the downloaded Dalamud library path. Restore and build plugin projects with matching configuration, platform and runtime; stop on restore failure.
- Keep build tokens read-only and release writes in a separate job. Use packaged manifest versions for untagged releases.
- Local launchers build the plugin directly in the pinned environment and return its exit status.

## Unreleased

- Match regular/compact Main pane and footer spacing to their approved references, right-align speech actions when they fit, and retain complete translated preset fields. Preserve native title geometry, menus, focus and control IDs.
- Restore Mini's approved title, labels, speech and separator positions; wrap speech to the visible pane and restore font/style state after drawing. Retain native close/collapse controls, saved configuration, voice behavior and version 2.1.0.3.
- Keep translated Settings tabs and Piper catalog columns at their measured widths with native scrolling. Preserve title bearings and button descenders, align the Main toolbar, and wrap explanatory text to the visible pane. Numeric editors retain the installed native binding's zero-step defaults.
- Restore approved action icons and compact status-panel styling. Keep translated controls and native editors readable with whole-control reflow and horizontal scrolling, retaining numeric steps and control identities.
- Preserve empty service arguments and their numbered identities during UI localization without altering raw names or formatted values.
- Adopt the approved AethertekUI Main and read-only Mini designs with shared regular/compact spacing, preserved native control identities and retained Settings/Quick Setup actions.
- Add fourteen embedded UI language resources, including Vietnamese, Brazilian Portuguese, Indonesian, Polish and Turkish, alongside managed Latin/Cyrillic/CJK/symbol fonts and header/Settings language and whole-theme colour selectors. UI language remains separate from voice selection and spoken content.
- Localize the DTR On/Off labels and tooltip through the existing appearance cache in all fourteen languages, retaining glyph modes, preset names and the click action.
- Keep configuration schema and plugin version unchanged, preserve existing release assets, and include the sibling AethertekUI library in the local and Actions build payload. In-game visual/glyph acceptance remains pending.

- Build only the plugin project in GitHub Actions so test and regression projects do not block production artifacts.

- Added a permanent three-step Quick Setup tab for mode/preset selection, local speech preparation with Windows fallback, required audio testing, and explicit enablement.
- Added first-run-only setup persistence through configuration schema v12 while preserving all migrated user settings.
- Documented preset descriptions and optional Imaginary Fren behavior in setup.
- Replaced inaccurate beacon/navigation copy across plugin metadata, public documentation, developer checks, and Aethertek pages.

## 2026-03-25

- Bootstrapped the `Dheacon` repository shell.
- Added the Dalamud project, solution, plugin manifest, windows, and DTR/Ko-fi baseline.
- Added icon assets at `images\iconHQ.png` and `images\icon.png`.
- Added the initial import guide and README.
