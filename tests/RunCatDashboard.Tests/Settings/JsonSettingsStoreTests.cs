using System.Text.Json;
using System.IO;
using RunCatDashboard.App.Interop;
using RunCatDashboard.App.Settings;
using RunCatDashboard.App.Windowing;

namespace RunCatDashboard.Tests.Settings;

public sealed class JsonSettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "RunCatDashboard.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task MissingFile_ReturnsDefaults()
    {
        var store = CreateStore();

        SettingsLoadResult result = await store.LoadAsync();

        Assert.Equal(AppSettings.Defaults, result.Settings);
        Assert.Null(result.Diagnostic);
    }

    [Fact]
    public async Task SchemaV6_RoundTripsAllContractFields()
    {
        var visibilityHotKey = new OverlayHotKeyGesture(
            false, true, true, true, OverlayHotKeyKey.F11);
        var expected = new AppSettings(
            6,
            new WindowSettings(-420.5, 18.25, false, visibilityHotKey),
            new OverlaySettings(
                OverlayInteractionMode.Interactive,
                new OverlayHotKeyGesture(true, false, true, true, OverlayHotKeyKey.F12),
                OverlaySizeMode.Expanded,
                new OverlayFieldSettings(
                    false, true, true, false, true, true, false, true)),
            new MetricsSettings(5000),
            new StartupSettings(true))
        {
            Appearance = new AppearanceSettings(ThemePreference.Dark),
            Animation = new AnimationSettings(
                "custom-0123456789abcdef0123456789abcdef",
                AnimationSpeedPreference.Fast,
                AnimationSettings.CurrentFormatVersion)
        };
        var store = CreateStore();

        await store.SaveAsync(expected);
        SettingsLoadResult result = await store.LoadAsync();

        Assert.Equal(expected, result.Settings);
        string json = await File.ReadAllTextAsync(Path.Combine(_directory, "settings.json"));
        Assert.Contains("\"version\": 6", json);
        Assert.Contains("\"themePreference\": \"Dark\"", json);
        Assert.Contains("\"selectedAnimationId\": \"custom-0123456789abcdef0123456789abcdef\"", json);
        Assert.Contains("\"speedPreference\": \"Fast\"", json);
        Assert.Contains("\"sizeMode\": \"Expanded\"", json);
        Assert.Contains("\"showHotKeyHints\": true", json);
        Assert.Contains("\"visibilityHotKey\"", json);
        Assert.Contains("\"interactionHotKey\"", json);
        Assert.Contains("\"key\": \"F12\"", json);
        Assert.DoesNotContain("displayText", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("usageWarning", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("width", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("fullscreen", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SchemaV3_LegacyComputedHotKeyPropertiesAreIgnoredAndRecomputed()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), """
            {
              "version": 3,
              "window": {
                "left": null,
                "top": null,
                "isDashboardVisible": true,
                "visibilityHotKey": {
                  "control": true,
                  "alt": true,
                  "shift": true,
                  "windows": false,
                  "key": "D",
                  "displayText": "舊的錯誤顯示值",
                  "usageWarning": "舊的錯誤警告"
                }
              },
              "overlay": {
                "interactionMode": "ClickThrough",
                "interactionHotKey": {
                  "control": true,
                  "alt": false,
                  "shift": false,
                  "windows": false,
                  "key": "S",
                  "displayText": "不可採用此值",
                  "usageWarning": null
                }
              },
              "metrics": { "samplingIntervalMilliseconds": 1000 },
              "startup": { "runAtLoginRequested": false }
            }
            """);

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Null(result.Diagnostic);
        Assert.Equal("Ctrl + Alt + Shift + D",
            result.Settings.Window.VisibilityHotKey!.DisplayText);
        Assert.Equal("Ctrl + S", result.Settings.Overlay.InteractionHotKey!.DisplayText);
        Assert.Equal(
            OverlayHotKeyGesture.CommonApplicationGestureWarning,
            result.Settings.Overlay.InteractionHotKey.UsageWarning);
    }

    [Fact]
    public async Task SchemaV1_MigratesWithoutLosingExistingValuesAndUsesDefaultHotKey()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), """
            {
              "version": 1,
              "window": { "left": -420.5, "top": 18.25, "isDashboardVisible": false },
              "overlay": { "interactionMode": "Interactive" },
              "metrics": { "samplingIntervalMilliseconds": 5000 },
              "startup": { "runAtLoginRequested": true }
            }
            """);

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Equal(6, result.Settings.Version);
        Assert.Equal(ThemePreference.System, result.Settings.Appearance.ThemePreference);
        Assert.Equal(
            new WindowSettings(
                -420.5,
                18.25,
                false,
                OverlayHotKeyGesture.DashboardVisibilityDefault),
            result.Settings.Window);
        Assert.Equal(OverlayInteractionMode.Interactive, result.Settings.Overlay.InteractionMode);
        Assert.Equal(OverlayHotKeyGesture.Default, result.Settings.Overlay.InteractionHotKey);
        Assert.Equal(OverlaySizeMode.Standard, result.Settings.Overlay.SizeMode);
        Assert.Equal(OverlayFieldSettings.ForMode(OverlaySizeMode.Standard),
            result.Settings.Overlay.Fields);
        Assert.Equal(5000, result.Settings.Metrics.SamplingIntervalMilliseconds);
        Assert.True(result.Settings.Startup.RunAtLoginRequested);
        Assert.Null(result.Diagnostic);
    }

    [Fact]
    public async Task SchemaV2_MissingVisibilityHotKey_UsesDashboardDefault()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), """
            {
              "version": 2,
              "window": { "left": 12.5, "top": -8.25, "isDashboardVisible": false },
              "overlay": {
                "interactionMode": "Interactive",
                "interactionHotKey": {
                  "control": true, "alt": false, "shift": true, "windows": false, "key": "F8"
                }
              },
              "metrics": { "samplingIntervalMilliseconds": 500 },
              "startup": { "runAtLoginRequested": true }
            }
            """);

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Equal(6, result.Settings.Version);
        Assert.Equal(ThemePreference.System, result.Settings.Appearance.ThemePreference);
        Assert.Equal(OverlayHotKeyGesture.DashboardVisibilityDefault,
            result.Settings.Window.VisibilityHotKey);
        Assert.Equal(OverlayHotKeyKey.F8, result.Settings.Overlay.InteractionHotKey!.Key);
        Assert.Equal(12.5, result.Settings.Window.Left);
        Assert.Equal(-8.25, result.Settings.Window.Top);
        Assert.False(result.Settings.Window.IsDashboardVisible);
        Assert.Equal(500, result.Settings.Metrics.SamplingIntervalMilliseconds);
        Assert.True(result.Settings.Startup.RunAtLoginRequested);
        Assert.Equal(OverlaySizeMode.Standard, result.Settings.Overlay.SizeMode);
        Assert.Equal(OverlayFieldSettings.ForMode(OverlaySizeMode.Standard),
            result.Settings.Overlay.Fields);
    }

    [Fact]
    public async Task SchemaV3_MigratesToStandardPresentationDefaults()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), """
            {
              "version": 3,
              "window": { "left": 10, "top": 20, "isDashboardVisible": true },
              "overlay": { "interactionMode": "ClickThrough" },
              "metrics": { "samplingIntervalMilliseconds": 1000 },
              "startup": { "runAtLoginRequested": false }
            }
            """);

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Equal(6, result.Settings.Version);
        Assert.Equal(ThemePreference.System, result.Settings.Appearance.ThemePreference);
        Assert.Equal(10, result.Settings.Window.Left);
        Assert.Equal(20, result.Settings.Window.Top);
        Assert.Equal(OverlaySizeMode.Standard, result.Settings.Overlay.SizeMode);
        Assert.Equal(OverlayFieldSettings.ForMode(OverlaySizeMode.Standard),
            result.Settings.Overlay.Fields);
    }

    [Fact]
    public async Task SchemaV4_MigratesMissingAppearanceToSystemAndVersion5()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), """
            {
              "version": 4,
              "window": { "isDashboardVisible": true },
              "overlay": { "interactionMode": "ClickThrough" },
              "metrics": { "samplingIntervalMilliseconds": 1000 },
              "startup": { "runAtLoginRequested": false }
            }
            """);

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Null(result.Diagnostic);
        Assert.Equal(6, result.Settings.Version);
        Assert.Equal(ThemePreference.System, result.Settings.Appearance.ThemePreference);
    }

    [Theory]
    [InlineData("FutureTheme")]
    [InlineData(null)]
    public async Task SchemaV5_MissingOrUnknownThemeFallsBackToSystem(string? theme)
    {
        Directory.CreateDirectory(_directory);
        string appearance = theme is null
            ? "{ }"
            : $$"""{ "themePreference": "{{theme}}" }""";
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), $$"""
            {
              "version": 5,
              "appearance": {{appearance}},
              "window": { "isDashboardVisible": true },
              "overlay": { "interactionMode": "ClickThrough" },
              "metrics": { "samplingIntervalMilliseconds": 1000 },
              "startup": { "runAtLoginRequested": false }
            }
            """);

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Null(result.Diagnostic);
        Assert.Equal(ThemePreference.System, result.Settings.Appearance.ThemePreference);
    }

    [Fact]
    public async Task SchemaV5_NullThemeFallsBackToSystem()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), """
            {
              "version": 5,
              "appearance": { "themePreference": null },
              "window": { "isDashboardVisible": true },
              "overlay": { "interactionMode": "ClickThrough" },
              "metrics": { "samplingIntervalMilliseconds": 1000 },
              "startup": { "runAtLoginRequested": false }
            }
            """);

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Null(result.Diagnostic);
        Assert.Equal(ThemePreference.System, result.Settings.Appearance.ThemePreference);
    }

    [Theory]
    [InlineData("FutureMode", OverlaySizeMode.Standard)]
    [InlineData("Compact", OverlaySizeMode.Compact)]
    public async Task SchemaV4_UnknownOrMissingPresentationValuesUseModeDefaults(
        string sizeMode,
        OverlaySizeMode expectedMode)
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), $$"""
            {
              "version": 4,
              "window": { "isDashboardVisible": true },
              "overlay": {
                "interactionMode": "ClickThrough",
                "sizeMode": "{{sizeMode}}"
              },
              "metrics": { "samplingIntervalMilliseconds": 1000 },
              "startup": { "runAtLoginRequested": false }
            }
            """);

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Equal(expectedMode, result.Settings.Overlay.SizeMode);
        Assert.Equal(OverlayFieldSettings.ForMode(expectedMode), result.Settings.Overlay.Fields);
    }

    [Fact]
    public async Task SchemaV4_CatOnlyNormalizesAllFieldsOff()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), """
            {
              "version": 4,
              "window": { "isDashboardVisible": true },
              "overlay": {
                "interactionMode": "ClickThrough",
                "sizeMode": "CatOnly",
                "fields": {
                  "showCpu": true,
                  "showMemory": true,
                  "showUsedAndTotalMemory": true,
                  "showLastUpdated": true,
                  "showSamplingStatus": true,
                  "showRecentCpuHistory": true,
                  "showInteractionMode": true,
                  "showHotKeyHints": true
                }
              },
              "metrics": { "samplingIntervalMilliseconds": 1000 },
              "startup": { "runAtLoginRequested": false }
            }
            """);

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Equal(OverlayFieldSettings.ForMode(OverlaySizeMode.CatOnly),
            result.Settings.Overlay.Fields);
    }

    [Fact]
    public async Task SchemaV3_ColdStartRegistersBothPersistedHotKeysInsteadOfDefaults()
    {
        var persistedInteraction = new OverlayHotKeyGesture(
            false, true, true, true, OverlayHotKeyKey.F8);
        var persistedVisibility = new OverlayHotKeyGesture(
            true, false, true, true, OverlayHotKeyKey.F9);
        await CreateStore().SaveAsync(AppSettings.Defaults with
        {
            Window = AppSettings.Defaults.Window with
            {
                VisibilityHotKey = persistedVisibility
            },
            Overlay = AppSettings.Defaults.Overlay with
            {
                InteractionHotKey = persistedInteraction
            }
        });
        SettingsLoadResult loaded = await CreateStore().LoadAsync();
        var native = new RecordingGlobalHotKeyApi();
        using var controller = new GlobalHotKeyController(
            native,
            initialInteractionGesture: loaded.Settings.Overlay.InteractionHotKey,
            initialVisibilityGesture: loaded.Settings.Window.VisibilityHotKey);

        controller.RegisterAll(new nint(1234));

        Assert.Contains(native.Registrations, registration =>
            registration.Identifier == GlobalHotKeyController.InteractionHotKeyIdentifier &&
            registration.VirtualKey == (uint)persistedInteraction.Key);
        Assert.Contains(native.Registrations, registration =>
            registration.Identifier == GlobalHotKeyController.VisibilityHotKeyIdentifier &&
            registration.VirtualKey == (uint)persistedVisibility.Key);
        Assert.DoesNotContain(native.Registrations, registration =>
            registration.Identifier == GlobalHotKeyController.InteractionHotKeyIdentifier &&
            registration.VirtualKey == (uint)OverlayHotKeyGesture.Default.Key);
    }

    [Fact]
    public void Normalize_PreservesValidCustomHotKey()
    {
        var gesture = new OverlayHotKeyGesture(
            true, false, true, true, OverlayHotKeyKey.D7);
        AppSettings settings = AppSettings.Defaults with
        {
            Overlay = AppSettings.Defaults.Overlay with
            {
                InteractionHotKey = gesture
            }
        };

        AppSettings normalized = AppSettingsValidator.Normalize(settings);

        Assert.Equal(gesture, normalized.Overlay.InteractionHotKey);
    }

    [Fact]
    public void Normalize_PreservesValidCustomVisibilityHotKey()
    {
        var gesture = new OverlayHotKeyGesture(
            true, false, true, true, OverlayHotKeyKey.D7);
        AppSettings settings = AppSettings.Defaults with
        {
            Window = AppSettings.Defaults.Window with
            {
                VisibilityHotKey = gesture
            }
        };

        AppSettings normalized = AppSettingsValidator.Normalize(settings);

        Assert.Equal(gesture, normalized.Window.VisibilityHotKey);
    }

    [Fact]
    public async Task InvalidSavedHotKey_UsesDefaultWithoutDiscardingOtherSettings()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), """
            {
              "version": 2,
              "window": { "isDashboardVisible": false },
              "overlay": {
                "interactionMode": "Interactive",
                "interactionHotKey": {
                  "control": false,
                  "alt": false,
                  "shift": false,
                  "windows": false,
                  "key": "A"
                }
              },
              "metrics": { "samplingIntervalMilliseconds": 500 },
              "startup": { "runAtLoginRequested": true }
            }
            """);

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Equal(OverlayHotKeyGesture.Default, result.Settings.Overlay.InteractionHotKey);
        Assert.False(result.Settings.Window.IsDashboardVisible);
        Assert.Equal(OverlayInteractionMode.Interactive, result.Settings.Overlay.InteractionMode);
        Assert.Equal(500, result.Settings.Metrics.SamplingIntervalMilliseconds);
        Assert.True(result.Settings.Startup.RunAtLoginRequested);
    }

    [Fact]
    public async Task UnknownFieldsAreIgnored_AndInvalidValuesUseSpecifiedFallbacks()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), """
            {
              "version": 1,
              "future": { "value": 42 },
              "window": { "left": -100, "top": null, "isDashboardVisible": false },
              "overlay": { "interactionMode": "FutureMode" },
              "metrics": { "samplingIntervalMilliseconds": 777 },
              "startup": { "runAtLoginRequested": true }
            }
            """);

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Null(result.Settings.Window.Left);
        Assert.Null(result.Settings.Window.Top);
        Assert.False(result.Settings.Window.IsDashboardVisible);
        Assert.Equal(OverlayInteractionMode.ClickThrough, result.Settings.Overlay.InteractionMode);
        Assert.Equal(1000, result.Settings.Metrics.SamplingIntervalMilliseconds);
        Assert.True(result.Settings.Startup.RunAtLoginRequested);
    }

    [Theory]
    [InlineData("{ bad json", "settings.corrupt-")]
    [InlineData("{ \"version\": 9 }", "settings.unsupported-v9-")]
    public async Task MalformedOrUnsupported_IsBackedUpAndUsesDefaults(
        string json,
        string backupPrefix)
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), json);

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Equal(AppSettings.Defaults, result.Settings);
        Assert.NotNull(result.Diagnostic);
        Assert.False(File.Exists(Path.Combine(_directory, "settings.json")));
        Assert.Single(Directory.EnumerateFiles(_directory, $"{backupPrefix}*.json"));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("\"settings\"")]
    [InlineData("42")]
    [InlineData("{ \"version\": \"6\" }")]
    [InlineData("{ \"version\": null }")]
    [InlineData("{ \"version\": true }")]
    [InlineData("{ \"version\": {} }")]
    [InlineData("{ \"version\": [] }")]
    public async Task ValidJsonWithInvalidRootOrVersionType_IsBackedUpAndUsesDefaults(string json)
    {
        Directory.CreateDirectory(_directory);
        string settingsPath = Path.Combine(_directory, "settings.json");
        await File.WriteAllTextAsync(settingsPath, json);

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Equal(AppSettings.Defaults, result.Settings);
        Assert.NotNull(result.Diagnostic);
        Assert.False(File.Exists(settingsPath));
        Assert.Single(Directory.EnumerateFiles(_directory, "settings.corrupt-*.json"));
    }

    [Fact]
    public async Task InvalidBackups_ArePrunedToNewestThreeCombined()
    {
        Directory.CreateDirectory(_directory);
        for (int index = 0; index < 5; index++)
        {
            await File.WriteAllTextAsync(
                Path.Combine(_directory, "settings.json"),
                index % 2 == 0 ? "bad" : $"{{ \"version\": {index + 2} }}");
            await CreateStore().LoadAsync();
            await Task.Delay(20);
        }

        Assert.Equal(3, Directory.EnumerateFiles(_directory, "settings.*-*.json").Count());
    }

    [Fact]
    public async Task InvalidBackup_IsKeptWhenItsFileTimeIsOlderThanExistingBackups()
    {
        Directory.CreateDirectory(_directory);
        for (int index = 0; index < 3; index++)
        {
            await File.WriteAllTextAsync(
                Path.Combine(_directory, $"settings.corrupt-existing-{index}.json"), "old");
        }
        string settingsPath = Path.Combine(_directory, "settings.json");
        await File.WriteAllTextAsync(settingsPath, "{ \"version\": 7 }");
        File.SetLastWriteTimeUtc(settingsPath, DateTime.UtcNow.AddDays(-30));

        await CreateStore().LoadAsync();

        Assert.Single(Directory.EnumerateFiles(_directory, "settings.unsupported-v7-*.json"));
        Assert.Equal(3, Directory.EnumerateFiles(_directory, "settings.*-*.json").Count());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Load_CleanupAndPruneFileErrorsDoNotPreventFallback(bool accessDenied)
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(Path.Combine(_directory, "settings.json"), "bad");
        var store = new JsonSettingsStore(
            _directory,
            new EnumerateFailingFileSystem(accessDenied
                ? new UnauthorizedAccessException("denied")
                : new IOException("unavailable")));

        SettingsLoadResult result = await store.LoadAsync();

        Assert.Equal(AppSettings.Defaults, result.Settings);
        string backup = Path.GetFileName(
            Assert.Single(Directory.EnumerateFiles(_directory, "settings.corrupt-*.json")));
        Assert.Contains(backup, result.Diagnostic);
    }

    [Fact]
    public async Task Load_WhenFileStaysLocked_KeepsOriginalAndBlocksSaving()
    {
        AppSettings original = AppSettings.Defaults with
        {
            Window = AppSettings.Defaults.Window with { Left = 123, Top = 45 }
        };
        await CreateStore().SaveAsync(original);
        string settingsPath = Path.Combine(_directory, "settings.json");
        int delays = 0;
        var store = new JsonSettingsStore(
            _directory,
            new PhysicalSettingsFileSystem(),
            delayAsync: (_, _) => { delays++; return Task.CompletedTask; });
        await using var service = new SettingsService(store);

        await using (new FileStream(
            settingsPath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            await service.LoadAsync();
        }

        Assert.Equal(JsonSettingsStore.ReadAttempts - 1, delays);
        Assert.Equal(AppSettings.Defaults, service.Current);
        Assert.True(service.IsExistingFileUnreadable);
        Assert.NotNull(service.LastDiagnostic);

        service.Update(current => current with
        {
            Window = current.Window with { IsDashboardVisible = false }
        });
        await service.FlushAsync();
        Assert.False(await service.TryReplaceCurrentAsync(current => current));

        SettingsLoadResult reloaded = await CreateStore().LoadAsync();
        Assert.Equal(original, reloaded.Settings);
        Assert.False(reloaded.IsExistingFileUnreadable);
        Assert.Empty(Directory.EnumerateFiles(_directory, "*.tmp"));
    }

    [Fact]
    public async Task Load_WhenFileIsLockedBriefly_RetriesAndLoadsSettings()
    {
        AppSettings original = AppSettings.Defaults with
        {
            Window = AppSettings.Defaults.Window with { Left = 123, Top = 45 }
        };
        await CreateStore().SaveAsync(original);
        var fileLock = new FileStream(
            Path.Combine(_directory, "settings.json"),
            FileMode.Open, FileAccess.Read, FileShare.None);
        var store = new JsonSettingsStore(
            _directory,
            new PhysicalSettingsFileSystem(),
            delayAsync: (_, _) => { fileLock.Dispose(); return Task.CompletedTask; });

        SettingsLoadResult result = await store.LoadAsync();

        Assert.Equal(original, result.Settings);
        Assert.Null(result.Diagnostic);
        await store.SaveAsync(AppSettings.Defaults);
    }

    [Fact]
    public async Task AtomicReplaceFailure_LeavesOldFileIntactAndCleansTemp()
    {
        Directory.CreateDirectory(_directory);
        string settingsPath = Path.Combine(_directory, "settings.json");
        const string original = "{ \"version\": 1, \"window\": null }";
        await File.WriteAllTextAsync(settingsPath, original);
        var fileSystem = new ReplaceFailingFileSystem();
        var store = new JsonSettingsStore(_directory, fileSystem);

        await Assert.ThrowsAsync<IOException>(() => store.SaveAsync(AppSettings.Defaults));

        Assert.Equal(original, await File.ReadAllTextAsync(settingsPath));
        Assert.Empty(Directory.EnumerateFiles(_directory, "*.tmp"));
    }

    [Fact]
    public async Task Load_CleansStaleSameDirectoryTemporaryFiles()
    {
        Directory.CreateDirectory(_directory);
        string stale = Path.Combine(_directory, ".settings.json.abcd.tmp");
        await File.WriteAllTextAsync(stale, "partial");

        SettingsLoadResult result = await CreateStore().LoadAsync();

        Assert.Equal(AppSettings.Defaults, result.Settings);
        Assert.False(File.Exists(stale));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    private JsonSettingsStore CreateStore() =>
        new(_directory, new PhysicalSettingsFileSystem());

    private sealed class RecordingGlobalHotKeyApi : INativeGlobalHotKeyApi
    {
        internal List<(int Identifier, uint Modifiers, uint VirtualKey)> Registrations { get; } = [];

        public void Register(nint windowHandle, int identifier, uint modifiers, uint virtualKey) =>
            Registrations.Add((identifier, modifiers, virtualKey));

        public void Unregister(nint windowHandle, int identifier)
        {
        }
    }

    private sealed class EnumerateFailingFileSystem(Exception failure) : ISettingsFileSystem
    {
        private readonly PhysicalSettingsFileSystem _inner = new();
        public bool FileExists(string path) => _inner.FileExists(path);
        public Task<string> ReadAllTextAsync(string path, CancellationToken token) =>
            _inner.ReadAllTextAsync(path, token);
        public Stream CreateWriteStream(string path) => _inner.CreateWriteStream(path);
        public void MoveFile(string source, string destination, bool overwrite) =>
            _inner.MoveFile(source, destination, overwrite);
        public void ReplaceFile(string source, string destination) =>
            _inner.ReplaceFile(source, destination);
        public void DeleteFile(string path) => _inner.DeleteFile(path);
        public void CreateDirectory(string path) => _inner.CreateDirectory(path);
        public IEnumerable<string> EnumerateFiles(string directory, string pattern) =>
            throw failure;
        public DateTime GetLastWriteTimeUtc(string path) => _inner.GetLastWriteTimeUtc(path);
    }

    private sealed class ReplaceFailingFileSystem : ISettingsFileSystem
    {
        private readonly PhysicalSettingsFileSystem _inner = new();
        public bool FileExists(string path) => _inner.FileExists(path);
        public Task<string> ReadAllTextAsync(string path, CancellationToken token) =>
            _inner.ReadAllTextAsync(path, token);
        public Stream CreateWriteStream(string path) => _inner.CreateWriteStream(path);
        public void MoveFile(string source, string destination, bool overwrite) =>
            _inner.MoveFile(source, destination, overwrite);
        public void ReplaceFile(string source, string destination) =>
            throw new IOException("configured replace failure");
        public void DeleteFile(string path) => _inner.DeleteFile(path);
        public void CreateDirectory(string path) => _inner.CreateDirectory(path);
        public IEnumerable<string> EnumerateFiles(string directory, string pattern) =>
            _inner.EnumerateFiles(directory, pattern);
        public DateTime GetLastWriteTimeUtc(string path) => _inner.GetLastWriteTimeUtc(path);
    }
}
