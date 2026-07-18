using SQLite;

namespace EpubReader.Models;

/// <summary>
/// Represents a single configured Calibre OPDS connection: a server (host/port/prefix) plus, optionally, a specific
/// library hosted on that server when the server exposes more than one library via <c>library_id</c>.
/// </summary>
[Table("CalibreLibrary")]
public class CalibreLibrary
{
	/// <summary>
	/// Gets or sets the unique identifier for this saved connection.
	/// </summary>
	[PrimaryKey]
	[Column("Id")]
	public Guid Id { get; set; } = Guid.NewGuid();

	/// <summary>
	/// Gets or sets the user-facing name for this library (e.g. "Home Server - Fiction").
	/// </summary>
	[Column("Name")]
	public string Name { get; set; } = string.Empty;

	/// <summary>
	/// Gets or sets a value indicating whether Bonjour auto-discovery should be used to locate this server.
	/// </summary>
	[Column("AutoDiscovery")]
	public bool AutoDiscovery { get; set; }

	/// <summary>
	/// Gets or sets the IP address or hostname of the Calibre content server.
	/// </summary>
	[Column("IPAddress")]
	public string IPAddress { get; set; } = "localhost";

	/// <summary>
	/// Gets or sets the port number used by the Calibre content server.
	/// </summary>
	[Column("Port")]
	public int Port { get; set; } = 8080;

	/// <summary>
	/// Gets or sets the URL prefix ("http" or "https") used to reach the server.
	/// </summary>
	[Column("UrlPrefix")]
	public string UrlPrefix { get; set; } = "http";

	/// <summary>
	/// Gets or sets the Calibre content server's internal library id (the <c>library_id</c> query parameter), when
	/// the server hosts more than one library. Null/empty for single-library servers.
	/// </summary>
	[Column("LibraryId")]
	public string? LibraryId { get; set; }

	/// <summary>
	/// Gets or sets an optional username for servers protected by basic auth.
	/// </summary>
	[Column("Username")]
	public string? Username { get; set; }

	/// <summary>
	/// Gets or sets an optional password for servers protected by basic auth.
	/// </summary>
	[Column("Password")]
	public string? Password { get; set; }

	/// <summary>
	/// Gets or sets the display order among saved libraries.
	/// </summary>
	[Column("SortOrder")]
	public int SortOrder { get; set; }

	/// <summary>
	/// Gets the base OPDS root feed URL for this connection, including <c>library_id</c> when set.
	/// </summary>
	[Ignore]
	public string OpdsRootUrl
	{
		get
		{
			var baseUrl = $"{UrlPrefix}://{IPAddress}:{Port}/opds";
			return string.IsNullOrWhiteSpace(LibraryId) ? baseUrl : $"{baseUrl}/?library_id={Uri.EscapeDataString(LibraryId)}";
		}
	}
}
