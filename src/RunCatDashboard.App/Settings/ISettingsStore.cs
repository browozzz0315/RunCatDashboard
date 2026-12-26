namespace RunCatDashboard.App.Settings;

internal sealed record SettingsLoadResult(AppSettings Settings, string? Diagnostic)
{
    /// <summary>
    /// The settings file exists but could not be read, so it must not be overwritten.
    /// </summary>
    public bool IsExistingFileUnreadable { get; init; }
}

internal interface IPreparedSettingsWrite : IDisposable
{
    void Commit();
}

internal interface ISettingsStore
{
    Task<SettingsLoadResult> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);

    Task<IPreparedSettingsWrite> PrepareSaveAsync(
        AppSettings settings,
        CancellationToken cancellationToken = default);
}
