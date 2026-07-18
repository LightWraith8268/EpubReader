using System.Collections.ObjectModel;
using EpubReader.ODPS;

namespace EpubReader.ViewModels;

/// <summary>
/// Manages the list of saved Calibre server/library connections: add, edit, delete, and select which one to browse.
/// Replaces the old single-server settings popup with a multi-library manager.
/// </summary>
public partial class CalibreSettingsPageViewModel : BaseViewModel
{
	[ObservableProperty]
	public partial ObservableCollection<CalibreLibrary> Libraries { get; set; } = [];

	[ObservableProperty]
	public partial bool IsEditing { get; set; }

	[ObservableProperty]
	public partial bool IsBusy { get; set; }

	[ObservableProperty]
	public partial string StatusMessage { get; set; } = string.Empty;

	// --- Add/edit form fields ---
	[ObservableProperty]
	public partial Guid EditingId { get; set; } = Guid.Empty;

	[ObservableProperty]
	public partial string Name { get; set; } = string.Empty;

	[ObservableProperty]
	public partial bool AutoDiscovery { get; set; }

	[ObservableProperty]
	public partial string IPAddress { get; set; } = "localhost";

	[ObservableProperty]
	public partial string Port { get; set; } = "8080";

	[ObservableProperty]
	public partial string UrlPrefix { get; set; } = "http";

	[ObservableProperty]
	public partial string? LibraryId { get; set; }

	[ObservableProperty]
	public partial string? Username { get; set; }

	[ObservableProperty]
	public partial string? Password { get; set; }

	// Auto-discovery is unreliable on mobile networks (multicast often blocked/throttled); match prior behavior.
	public static bool AutoDiscoverySupported => OperatingSystem.IsWindows() || OperatingSystem.IsMacOS();

	public CalibreSettingsPageViewModel()
	{
	}

	[RelayCommand]
	public async Task LoadLibraries()
	{
		var libraries = await db.GetCalibreLibraries();
		Libraries = [.. libraries];
		Logger.Info($"Loaded {Libraries.Count} saved Calibre libraries.");
	}

	[RelayCommand]
	public void AddNew()
	{
		EditingId = Guid.Empty;
		Name = string.Empty;
		AutoDiscovery = false;
		IPAddress = "localhost";
		Port = "8080";
		UrlPrefix = "http";
		LibraryId = null;
		Username = null;
		Password = null;
		StatusMessage = string.Empty;
		IsEditing = true;
	}

	[RelayCommand]
	public void EditLibrary(CalibreLibrary library)
	{
		ArgumentNullException.ThrowIfNull(library);
		EditingId = library.Id;
		Name = library.Name;
		AutoDiscovery = library.AutoDiscovery;
		IPAddress = library.IPAddress;
		Port = library.Port.ToString();
		UrlPrefix = library.UrlPrefix;
		LibraryId = library.LibraryId;
		Username = library.Username;
		Password = library.Password;
		StatusMessage = string.Empty;
		IsEditing = true;
	}

	[RelayCommand]
	public void CancelEdit()
	{
		IsEditing = false;
		StatusMessage = string.Empty;
	}

	[RelayCommand]
	public async Task DiscoverServer()
	{
		if (!AutoDiscoverySupported)
		{
			StatusMessage = "Auto discovery isn't available on this platform. Enter the server address manually.";
			return;
		}

		IsBusy = true;
		StatusMessage = "Searching for Calibre servers...";
		try
		{
			var servers = await CalibreZeroConf.DiscoverCalibreServers();
			if (servers.Count == 0)
			{
				StatusMessage = "No Calibre servers found on the network.";
				return;
			}
			IPAddress = servers[0].IpAddress;
			Port = servers[0].Port.ToString();
			StatusMessage = $"Found server at {IPAddress}:{Port}.";
		}
		finally
		{
			IsBusy = false;
		}
	}

	/// <summary>
	/// Validates the entered server address, then probes its root OPDS feed. Single-library servers save directly;
	/// servers exposing multiple libraries (via distinct <c>library_id</c> sub-catalog entries) are saved one row per
	/// discovered library so they can all be browsed independently.
	/// </summary>
	[RelayCommand]
	public async Task SaveLibrary()
	{
		if (!int.TryParse(Port, out var port))
		{
			StatusMessage = "Port must be a number.";
			return;
		}

		var baseUrl = $"{UrlPrefix}://{IPAddress}:{port}";
		IsBusy = true;
		StatusMessage = "Validating server...";
		try
		{
			if (!NetworkChecker.IsAddressLocalOrPermittedExternal(baseUrl))
			{
				StatusMessage = "Server must be local, or external over HTTPS.";
				return;
			}
			if (!await NetworkChecker.ValidateNetworkConnection($"{baseUrl}/opds"))
			{
				StatusMessage = $"Could not connect to {baseUrl}.";
				return;
			}
			if (UrlPrefix.Equals("https", StringComparison.OrdinalIgnoreCase) && !await NetworkChecker.ValidateSSLCertificate(baseUrl))
			{
				StatusMessage = "SSL certificate validation failed.";
				return;
			}

			// Editing an existing single entry: keep it a single row, don't re-run multi-library discovery.
			if (EditingId != Guid.Empty)
			{
				var existing = await db.GetCalibreLibrary(EditingId) ?? new CalibreLibrary { Id = EditingId };
				existing.Name = Name;
				existing.AutoDiscovery = AutoDiscovery;
				existing.IPAddress = IPAddress;
				existing.Port = port;
				existing.UrlPrefix = UrlPrefix;
				existing.LibraryId = string.IsNullOrWhiteSpace(LibraryId) ? null : LibraryId;
				existing.Username = string.IsNullOrWhiteSpace(Username) ? null : Username;
				existing.Password = string.IsNullOrWhiteSpace(Password) ? null : Password;
				await db.SaveCalibreLibrary(existing);
				await LoadLibraries();
				IsEditing = false;
				return;
			}

			var feedReader = new FeedReader();
			var rootFeed = await feedReader.GetFeedAsync($"{baseUrl}/opds");
			var discoveredLibraries = ExtractLibraryChoices(rootFeed);

			var nextSortOrder = Libraries.Count == 0 ? 0 : Libraries.Max(l => l.SortOrder) + 1;
			if (discoveredLibraries.Count > 1)
			{
				Logger.Info($"Server exposes {discoveredLibraries.Count} libraries; saving one entry per library.");
				foreach (var (libraryId, title) in discoveredLibraries)
				{
					await db.SaveCalibreLibrary(new CalibreLibrary
					{
						Name = string.IsNullOrWhiteSpace(Name) ? title : $"{Name} - {title}",
						AutoDiscovery = AutoDiscovery,
						IPAddress = IPAddress,
						Port = port,
						UrlPrefix = UrlPrefix,
						LibraryId = libraryId,
						Username = string.IsNullOrWhiteSpace(Username) ? null : Username,
						Password = string.IsNullOrWhiteSpace(Password) ? null : Password,
						SortOrder = nextSortOrder++,
					});
				}
				StatusMessage = $"Saved {discoveredLibraries.Count} libraries from this server.";
			}
			else
			{
				await db.SaveCalibreLibrary(new CalibreLibrary
				{
					Name = string.IsNullOrWhiteSpace(Name) ? $"{IPAddress}:{port}" : Name,
					AutoDiscovery = AutoDiscovery,
					IPAddress = IPAddress,
					Port = port,
					UrlPrefix = UrlPrefix,
					LibraryId = string.IsNullOrWhiteSpace(LibraryId) ? null : LibraryId,
					Username = string.IsNullOrWhiteSpace(Username) ? null : Username,
					Password = string.IsNullOrWhiteSpace(Password) ? null : Password,
					SortOrder = nextSortOrder,
				});
			}

			await LoadLibraries();
			IsEditing = false;
		}
		catch (Exception ex)
		{
			Logger.Error($"Failed to save Calibre library: {ex.Message}");
			StatusMessage = "Failed to connect. Check the address and try again.";
		}
		finally
		{
			IsBusy = false;
		}
	}

	/// <summary>
	/// Inspects a root OPDS feed for sub-catalog entries that look like distinct Calibre libraries (each linking to
	/// its own <c>library_id</c>). Returns an empty/single-item result for ordinary single-library servers.
	/// </summary>
	static List<(string LibraryId, string Title)> ExtractLibraryChoices(OpdsFeed rootFeed)
	{
		var choices = new List<(string LibraryId, string Title)>();
		foreach (var entry in rootFeed.Entries)
		{
			var href = entry.Links.FirstOrDefault(l => !string.IsNullOrEmpty(l.Href) && l.Href.Contains("library_id=", StringComparison.OrdinalIgnoreCase))?.Href;
			if (href is null)
			{
				continue;
			}
			var query = href[(href.IndexOf("library_id=", StringComparison.OrdinalIgnoreCase) + "library_id=".Length)..];
			var libraryId = Uri.UnescapeDataString(query.Split('&')[0]);
			if (!string.IsNullOrWhiteSpace(libraryId))
			{
				choices.Add((libraryId, entry.Title ?? libraryId));
			}
		}
		return choices;
	}

	[RelayCommand]
	public async Task DeleteLibrary(CalibreLibrary library)
	{
		ArgumentNullException.ThrowIfNull(library);
		await db.RemoveCalibreLibrary(library.Id);
		await LoadLibraries();
	}

	/// <summary>
	/// Selects a library to browse: notifies the Calibre page and closes the popup.
	/// </summary>
	[RelayCommand]
	public void SelectLibrary(CalibreLibrary library)
	{
		ArgumentNullException.ThrowIfNull(library);
		WeakReferenceMessenger.Default.Send(new CalibreLibrarySelectedMessage(library.Id));
	}
}
