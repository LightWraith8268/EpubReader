using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;

#if ANDROID
using CommunityToolkit.Maui.Core.Platform;
#endif

namespace EpubReader.ViewModels;

/// <summary>
/// Serves as a base class for view models, providing common functionality such as access to the application's
/// dispatcher and database service, as well as handling theme changes on Android.
/// </summary>
/// <remarks>This class implements <see cref="IDisposable"/> to manage resources, particularly for handling theme
/// change events on Android. It provides properties for accessing the application's dispatcher and database service,
/// and includes a property for managing the current book instance.</remarks>
public partial class BaseViewModel : ObservableObject, IDisposable
{
	/// <summary>
	/// Gets or sets the <see cref="CancellationTokenSource"/> used to manage cancellation tokens.
	/// </summary>

	[ObservableProperty]
	public partial CancellationTokenSource CancellationTokenSource { get; set; } = new CancellationTokenSource();


	/// <summary>
	/// Gets the logger instance associated with the <see cref="BaseViewModel"/>.
	/// </summary>
	/// <remarks>This logger is used for logging messages related to the operations and state of the <see
	/// cref="BaseViewModel"/>. It is initialized using the <see cref="LoggerFactory"/> with the name of the view
	/// model.</remarks>
	public readonly ILogger Logger = LoggerFactory.GetLogger(nameof(BaseViewModel));
	/// <summary>
	/// Gets the dispatcher associated with the current application.
	/// </summary>
	public readonly IDispatcher Dispatcher = Application.Current?.Dispatcher ?? throw new InvalidOperationException();
	bool disposedValue;

	/// <summary>
	/// Gets or sets the database service used by the application.
	/// </summary>
	public IDb db { get; set; } = Application.Current?.Handler.MauiContext?.Services.GetRequiredService<IDb>() ?? throw new InvalidOperationException();


	/// <summary>
	/// Gets or sets the current book instance.
	/// </summary>
	[ObservableProperty]
	public partial Book Book { get; set; }

	public BaseViewModel()
	{
		Book = new();
#if ANDROID
		ArgumentNullException.ThrowIfNull(Application.Current);
		StatusBar.SetStyle(StatusBarStyle.LightContent);
		Current_RequestedThemeChanged(Application.Current, new AppThemeChangedEventArgs(Application.Current.RequestedTheme));
		Application.Current.RequestedThemeChanged += Current_RequestedThemeChanged;
#endif
	}

#if ANDROID
	static void Current_RequestedThemeChanged(object? sender, AppThemeChangedEventArgs e)
	{
		if (e.RequestedTheme == AppTheme.Dark)
		{
			StatusBar.SetColor(Color.FromArgb("#121212"));
		}
		else
		{
			StatusBar.SetColor(Color.FromArgb("#3E8EED"));
		}
	}
#endif

	/// <summary>
	/// Sorts a list of books by their author names.
	/// </summary>
	/// <remarks>The sorting is case-insensitive and uses ordinal comparison.</remarks>
	/// <param name="books">The list of books to be sorted. Cannot be null.</param>
	/// <param name="ascending">A boolean value indicating the sort order.  true to sort in ascending order (A-Z);  false to sort in descending
	/// order (Z-A).</param>
	/// <returns>A new list of books sorted by author names in the specified order.</returns>
	public List<Book> SortByAuthor(List<Book> books, bool ascending = true)
	{
		if (ascending)
		{
			Logger.Info("Sorting books by author (A-Z)");
			return [.. books.OrderBy(b => b.Author, StringComparer.OrdinalIgnoreCase)];
		}
		Logger.Info("Sorting books by author (Z-A)");
		return [.. books.OrderByDescending(b => b.Author, StringComparer.OrdinalIgnoreCase)];
	}

	/// <summary>
	/// Sorts a list of books by their titles in either ascending or descending order.
	/// </summary>
	/// <param name="books">The list of books to be sorted. Cannot be null.</param>
	/// <param name="ascending">A boolean value indicating the sort order.  <see langword="true"/> to sort titles in ascending order (A-Z);  <see
	/// langword="false"/> to sort in descending order (Z-A).</param>
	/// <returns>A new list of books sorted by title according to the specified order.</returns>
	public List<Book> SortByTitle(List<Book> books, bool ascending)
	{
		if (ascending)
		{
			Logger.Info("Sorting books by title (A-Z)");
			return [.. books.OrderBy(b => b.Title, StringComparer.OrdinalIgnoreCase)];
		}
		Logger.Info("Sorting books by title (Z-A)");
		return [.. books.OrderByDescending(b => b.Title, StringComparer.OrdinalIgnoreCase)];
	}

	/// <summary>
	/// Sorts a list of books by their series names.
	/// </summary>
	/// <param name="books">The list of books to be sorted. Cannot be null.</param>
	/// <param name="ascending">A boolean value indicating the sort order. true for A-Z, false for Z-A.</param>
	/// <returns>A new list of books sorted by series name. Books without series are placed at the end.</returns>
	public List<Book> SortBySeries(List<Book> books, bool ascending = true)
	{
		if (ascending)
		{
			Logger.Info("Sorting books by series (A-Z)");
			return [.. books.OrderBy(b => string.IsNullOrEmpty(b.Series) ? "ZZZZZ" : b.Series, StringComparer.OrdinalIgnoreCase)];
		}
		Logger.Info("Sorting books by series (Z-A)");
		return [.. books.OrderByDescending(b => string.IsNullOrEmpty(b.Series) ? "" : b.Series, StringComparer.OrdinalIgnoreCase)];
	}

	/// <summary>
	/// Sorts a list of books by their date added to library.
	/// </summary>
	/// <param name="books">The list of books to be sorted. Cannot be null.</param>
	/// <param name="ascending">A boolean value indicating the sort order. true for oldest first, false for newest first.</param>
	/// <returns>A new list of books sorted by date added.</returns>
	public List<Book> SortByRecentlyAdded(List<Book> books, bool ascending = true)
	{
		if (ascending)
		{
			Logger.Info("Sorting books by date added (oldest first)");
			return [.. books.OrderBy(b => b.DateAdded)];
		}
		Logger.Info("Sorting books by date added (newest first)");
		return [.. books.OrderByDescending(b => b.DateAdded)];
	}

	/// <summary>
	/// Sorts a list of books by their file size.
	/// </summary>
	/// <param name="books">The list of books to be sorted. Cannot be null.</param>
	/// <param name="ascending">A boolean value indicating the sort order. true for smallest first, false for largest first.</param>
	/// <returns>A new list of books sorted by file size.</returns>
	public List<Book> SortByFileSize(List<Book> books, bool ascending = true)
	{
		var booksWithSize = books.Select(b => new
		{
			Book = b,
			Size = File.Exists(b.FilePath) ? new System.IO.FileInfo(b.FilePath).Length : 0
		});

		if (ascending)
		{
			Logger.Info("Sorting books by file size (smallest first)");
			return [.. booksWithSize.OrderBy(x => x.Size).Select(x => x.Book)];
		}
		Logger.Info("Sorting books by file size (largest first)");
		return [.. booksWithSize.OrderByDescending(x => x.Size).Select(x => x.Book)];
	}

	/// <summary>
	/// Sorts a list of books by their language code.
	/// </summary>
	/// <param name="books">The list of books to be sorted. Cannot be null.</param>
	/// <param name="ascending">A boolean value indicating the sort order. true for A-Z, false for Z-A.</param>
	/// <returns>A new list of books sorted by language. Books without language are placed at the end.</returns>
	public List<Book> SortByLanguage(List<Book> books, bool ascending = true)
	{
		if (ascending)
		{
			Logger.Info("Sorting books by language (A-Z)");
			return [.. books.OrderBy(b => string.IsNullOrEmpty(b.Language) ? "ZZZZZ" : b.Language, StringComparer.OrdinalIgnoreCase)];
		}
		Logger.Info("Sorting books by language (Z-A)");
		return [.. books.OrderByDescending(b => string.IsNullOrEmpty(b.Language) ? "" : b.Language, StringComparer.OrdinalIgnoreCase)];
	}

	#region Zoom Helper Methods

	/// <summary>
	/// Converts a zoom scale to grid column count based on platform idiom.
	/// </summary>
	/// <param name="scale">Zoom scale (0.5 to 2.0). Lower values = more columns (zoomed out), higher values = fewer columns (zoomed in).</param>
	/// <returns>Number of columns (1-6), clamped by platform constraints.</returns>
	protected int ConvertZoomToColumns(double scale)
	{
		// Base calculation (inverse relationship: lower scale = more columns)
		int columns = scale switch
		{
			<= 0.5 => 6,
			<= 0.75 => 5,
			<= 1.0 => GetDefaultColumnsForPlatform(),
			<= 1.5 => 2,
			_ => 1
		};

		// Platform-specific constraints
		int maxColumns = DeviceInfo.Idiom == DeviceIdiom.Phone ? 4 : 6;
		return Math.Clamp(columns, 1, maxColumns);
	}

	/// <summary>
	/// Gets the default number of grid columns for the current platform.
	/// </summary>
	/// <returns>Default column count: Phone=2, Tablet=4, Desktop=5.</returns>
	protected int GetDefaultColumnsForPlatform()
	{
		if (DeviceInfo.Idiom == DeviceIdiom.Phone)
		{
			return 2;
		}
		else if (DeviceInfo.Idiom == DeviceIdiom.Tablet)
		{
			return 4;
		}
		else
		{
			return 5; // Desktop
		}
	}

	#endregion

	#region Toast Helper Methods

	/// <summary>
	/// Shows an informational toast message.
	/// </summary>
	/// <param name="message">The message to display.</param>
	/// <returns>A task representing the asynchronous operation.</returns>
	public async Task ShowInfoToastAsync(string message)
	{
		await Dispatcher.DispatchAsync(async () =>
			await Toast.Make(message, ToastDuration.Short, 12).Show());
		Logger.Info(message);
	}

	/// <summary>
	/// Shows an error toast message.
	/// </summary>
	/// <param name="message">The message to display.</param>
	/// <returns>A task representing the asynchronous operation.</returns>
	public async Task ShowErrorToastAsync(string message)
	{
		await Dispatcher.DispatchAsync(async () =>
			await Toast.Make(message, ToastDuration.Short, 12).Show());
		Logger.Error(message);
	}

	#endregion

	protected virtual void Dispose(bool disposing)
	{
		if (!disposedValue)
		{
			if (disposing)
			{
#if ANDROID
#pragma warning disable S1066 // Mergeable "if" statements should be combined
				if (Application.Current is not null)
				{
					Application.Current.RequestedThemeChanged -= Current_RequestedThemeChanged;
				}
#pragma warning restore S1066 // Mergeable "if" statements should be combined
#endif
			}

			disposedValue = true;
		}
	}

	public void Dispose()
	{
		Dispose(disposing: true);
		GC.SuppressFinalize(this);
	}

}