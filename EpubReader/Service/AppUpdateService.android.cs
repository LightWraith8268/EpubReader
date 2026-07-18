using System.Text.Json;
using Android.Content;
using AndroidX.Core.Content;
using ILogger = MetroLog.ILogger;
using LoggerFactory = MetroLog.LoggerFactory;

namespace EpubReader.Service;

/// <summary>
/// Android implementation of <see cref="IAppUpdateService"/>: polls the app's public GitHub repository for a newer
/// release and, when found, downloads the matching APK asset and hands it to Android's package installer.
/// </summary>
/// <remarks>Sideload-only. The repo (LightWraith8268/EpubReader) is public, so no auth token is required to read
/// its releases.</remarks>
public partial class AppUpdateService : IAppUpdateService
{
	static readonly ILogger logger = LoggerFactory.GetLogger(nameof(AppUpdateService));
	const string LatestReleaseUrl = "https://api.github.com/repos/LightWraith8268/EpubReader/releases/latest";

	static readonly HttpClient httpClient = CreateHttpClient();

	static HttpClient CreateHttpClient()
	{
		var client = new HttpClient();
		client.DefaultRequestHeaders.UserAgent.ParseAdd("EpubReader-UpdateChecker");
		client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
		return client;
	}

	/// <inheritdoc />
	public async Task<AppUpdateInfo?> CheckForUpdateAsync(CancellationToken cancellationToken = default)
	{
		try
		{
			using var response = await httpClient.GetAsync(LatestReleaseUrl, cancellationToken);
			if (!response.IsSuccessStatusCode)
			{
				logger.Warn($"GitHub releases check failed: {response.StatusCode}");
				return null;
			}

			using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
			using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
			var root = json.RootElement;

			var tagName = root.GetProperty("tag_name").GetString() ?? string.Empty;
			var latestVersion = tagName.TrimStart('v', 'V');
			var currentVersion = AppInfo.Current.VersionString;

			if (!IsNewerVersion(latestVersion, currentVersion))
			{
				logger.Info($"App is up to date (current: {currentVersion}, latest: {latestVersion}).");
				return null;
			}

			var expectedSuffix = IsDebugBuild ? "-debug.apk" : "-release.apk";
			foreach (var asset in root.GetProperty("assets").EnumerateArray())
			{
				var assetName = asset.GetProperty("name").GetString() ?? string.Empty;
				if (assetName.Contains("EpubReader", StringComparison.OrdinalIgnoreCase) && assetName.EndsWith(expectedSuffix, StringComparison.OrdinalIgnoreCase))
				{
					var downloadUrl = asset.GetProperty("browser_download_url").GetString();
					if (!string.IsNullOrEmpty(downloadUrl))
					{
						return new AppUpdateInfo(latestVersion, downloadUrl);
					}
				}
			}

			logger.Warn($"Release {tagName} has no matching APK asset (expected suffix: {expectedSuffix}).");
			return null;
		}
		catch (Exception ex)
		{
			logger.Error($"Failed to check for app update: {ex.Message}");
			return null;
		}
	}

	/// <inheritdoc />
	public async Task DownloadAndInstallAsync(string apkDownloadUrl, IProgress<int>? progress = null, CancellationToken cancellationToken = default)
	{
		var context = Android.App.Application.Context;
		var apkFile = new FileInfo(Path.Combine(FileSystem.Current.CacheDirectory, "update.apk"));
		if (apkFile.Exists)
		{
			apkFile.Delete();
		}

		using (var response = await httpClient.GetAsync(apkDownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
		{
			response.EnsureSuccessStatusCode();
			var totalBytes = response.Content.Headers.ContentLength ?? -1L;

			await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
			await using var output = new FileStream(apkFile.FullName, FileMode.Create, FileAccess.Write);

			var buffer = new byte[16 * 1024];
			long totalRead = 0;
			int bytesRead;
			int lastReportedPercent = -1;
			while ((bytesRead = await input.ReadAsync(buffer, cancellationToken)) != 0)
			{
				await output.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
				totalRead += bytesRead;
				if (totalBytes > 0)
				{
					var percent = (int)(totalRead * 100 / totalBytes);
					if (percent != lastReportedPercent)
					{
						lastReportedPercent = percent;
						progress?.Report(percent);
					}
				}
			}
		}

		var apkUri = FileProvider.GetUriForFile(context, $"{context.PackageName}.fileprovider", new Java.IO.File(apkFile.FullName))
			?? throw new InvalidOperationException("FileProvider could not resolve a content URI for the downloaded APK.");
		var installIntent = new Intent(Intent.ActionView);
		installIntent.SetDataAndType(apkUri, "application/vnd.android.package-archive");
		installIntent.SetFlags(ActivityFlags.NewTask | ActivityFlags.GrantReadUriPermission);
		context.StartActivity(installIntent);

		progress?.Report(100);
	}

	static bool IsDebugBuild =>
#if DEBUG
		true;
#else
		false;
#endif

	static bool IsNewerVersion(string latest, string current)
	{
		var latestParts = latest.Split('.').Select(p => int.TryParse(p, out var n) ? n : 0).ToArray();
		var currentParts = current.Split('.').Select(p => int.TryParse(p, out var n) ? n : 0).ToArray();
		var length = Math.Max(latestParts.Length, currentParts.Length);
		for (var i = 0; i < length; i++)
		{
			var latestPart = i < latestParts.Length ? latestParts[i] : 0;
			var currentPart = i < currentParts.Length ? currentParts[i] : 0;
			if (latestPart != currentPart)
			{
				return latestPart > currentPart;
			}
		}
		return false;
	}
}
