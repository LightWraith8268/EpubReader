namespace EpubReader.Interfaces;

/// <summary>
/// Represents an available update to the app itself, discovered from a GitHub release.
/// </summary>
/// <param name="Version">The newer version string (without the leading "v").</param>
/// <param name="ApkDownloadUrl">The direct download URL for the matching APK asset.</param>
public record AppUpdateInfo(string Version, string ApkDownloadUrl);

/// <summary>
/// Checks GitHub Releases for a newer build of the app and installs it via the Android package installer.
/// Sideload-only feature: this app is not distributed through an app store.
/// </summary>
public interface IAppUpdateService
{
	/// <summary>
	/// Checks the app's GitHub repository for a release newer than the currently running version.
	/// </summary>
	/// <returns>Update details if a newer release with a matching APK asset is available; otherwise <see langword="null"/>.</returns>
	Task<AppUpdateInfo?> CheckForUpdateAsync(CancellationToken cancellationToken = default);

	/// <summary>
	/// Downloads the APK at <paramref name="apkDownloadUrl"/> and launches the Android package installer.
	/// </summary>
	/// <param name="apkDownloadUrl">The APK download URL returned by <see cref="CheckForUpdateAsync"/>.</param>
	/// <param name="progress">Reports download progress as a percentage (0-100).</param>
	Task DownloadAndInstallAsync(string apkDownloadUrl, IProgress<int>? progress = null, CancellationToken cancellationToken = default);
}
