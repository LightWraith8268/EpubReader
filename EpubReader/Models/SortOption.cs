namespace EpubReader.Models;

/// <summary>
/// Defines available sorting options for book collections.
/// </summary>
public enum SortOption
{
	/// <summary>
	/// No sorting applied.
	/// </summary>
	None,

	/// <summary>
	/// Sort by book title alphabetically.
	/// </summary>
	Title,

	/// <summary>
	/// Sort by author name alphabetically.
	/// </summary>
	Author,

	/// <summary>
	/// Sort by published date.
	/// </summary>
	Date,

	/// <summary>
	/// Sort by series name alphabetically.
	/// </summary>
	Series,

	/// <summary>
	/// Sort by date added to library.
	/// </summary>
	RecentlyAdded,

	/// <summary>
	/// Sort by file size.
	/// </summary>
	FileSize,

	/// <summary>
	/// Sort by language code alphabetically.
	/// </summary>
	Language
}

/// <summary>
/// Defines sort direction.
/// </summary>
public enum SortDirection
{
	/// <summary>
	/// Sort in ascending order (A-Z, smallest to largest, oldest to newest).
	/// </summary>
	Ascending,

	/// <summary>
	/// Sort in descending order (Z-A, largest to smallest, newest to oldest).
	/// </summary>
	Descending
}

/// <summary>
/// Tracks the current sort state for a book collection.
/// </summary>
public class SortState
{
	/// <summary>
	/// Gets or sets the currently active sort option.
	/// </summary>
	public SortOption CurrentSort { get; set; } = SortOption.None;

	/// <summary>
	/// Gets or sets the current sort direction.
	/// </summary>
	public SortDirection Direction { get; set; } = SortDirection.Ascending;
}
