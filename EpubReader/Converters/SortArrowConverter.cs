using System.Globalization;
using EpubReader.Models;

namespace EpubReader.Converters;

/// <summary>
/// Converts a <see cref="SortState"/> to an arrow indicator (↑/↓) for the active sort option.
/// </summary>
/// <remarks>
/// This converter is used in XAML bindings to display directional arrows next to sort buttons.
/// It compares the provided <see cref="SortOption"/> parameter against the current sort state
/// and returns the appropriate arrow character based on the sort direction.
/// </remarks>
public class SortArrowConverter : IValueConverter
{
	/// <summary>
	/// Converts a <see cref="SortState"/> to an arrow string for display.
	/// </summary>
	/// <param name="value">The <see cref="SortState"/> instance from the binding.</param>
	/// <param name="targetType">The type of the binding target property (unused).</param>
	/// <param name="parameter">The <see cref="SortOption"/> name as a string (e.g., "Author", "Title").</param>
	/// <param name="culture">The culture to use in the converter (unused).</param>
	/// <returns>
	/// "↑" if the sort option matches and direction is ascending,
	/// "↓" if the sort option matches and direction is descending,
	/// or an empty string if the sort option is not active.
	/// </returns>
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		if (value is not SortState sortState || parameter is not string sortOptionStr)
		{
			return string.Empty;
		}

		if (!Enum.TryParse<SortOption>(sortOptionStr, out var sortOption))
		{
			return string.Empty;
		}

		if (sortState.CurrentSort != sortOption)
		{
			return string.Empty; // No arrow if not the active sort
		}

		return sortState.Direction == SortDirection.Ascending ? "↑" : "↓";
	}

	/// <summary>
	/// Not implemented. This converter only supports one-way binding.
	/// </summary>
	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		throw new NotImplementedException("SortArrowConverter only supports one-way binding.");
	}
}
