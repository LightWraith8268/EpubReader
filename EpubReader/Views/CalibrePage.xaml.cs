namespace EpubReader.Views;

public partial class CalibrePage : ContentPage
{
	static readonly ILogger logger = LoggerFactory.GetLogger(nameof(CalibrePage));
	CalibrePageViewModel viewModel => (CalibrePageViewModel)BindingContext;
	double startScale = 1.0;
	double currentScale = 1.0;

	public CalibrePage(CalibrePageViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}

	protected override async void OnNavigatedTo(NavigatedToEventArgs args)
	{
		base.OnNavigatedTo(args);

		// Load zoom settings
		await viewModel.LoadZoomSettings();
	}

	/// <summary>
	/// Handles the pinch gesture for zooming in/out on the calibre library grid.
	/// </summary>
	/// <param name="sender">The source of the event.</param>
	/// <param name="e">The <see cref="PinchGestureUpdatedEventArgs"/> containing gesture data.</param>
	void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e)
	{
		switch (e.Status)
		{
			case GestureStatus.Started:
				startScale = viewModel.CurrentZoomScale;
				break;

			case GestureStatus.Running:
				currentScale = startScale * e.Scale;
				currentScale = Math.Clamp(currentScale, 0.5, 2.0);
				viewModel.GridColumns = viewModel.ConvertZoomToColumns(currentScale);
				break;

			case GestureStatus.Completed:
				_ = viewModel.HandlePinchGestureCommand.ExecuteAsync(currentScale);
				break;
		}
	}

	void OnSearchBarTextChanged(object? sender, TextChangedEventArgs? e)
	{
		if (e is null)
		{
			logger.Warn("TextChangedEventArgs is null, cannot process search.");
			return;
		}
		var books = viewModel.Books.ToList();
		var results = e.NewTextValue;
		var allBooks = viewModel.BookList.ToList();
		logger.Info($"Search results: {results}");
		if (string.IsNullOrWhiteSpace(results))
		{
			books.Clear();
			if (allBooks.Count == books.Count)
			{
				logger.Info("Search text is empty, showing all books");
				return; // No need to update if already showing all books
			}
			viewModel.Books = [.. allBooks];
			viewModel.Logger.Info("Search text is empty, showing all books");
			return;
		}
		logger.Info($"Searching for books with title containing: {results}");
		var filteredTitles = allBooks.Where(b => b.Title.Contains(results, StringComparison.OrdinalIgnoreCase)).ToList();
		var filteredAuthors = allBooks.Where(b => b.Author.Contains(results, StringComparison.OrdinalIgnoreCase)).ToList();

		var filteredBooks = filteredTitles.Union(filteredAuthors).ToList();
		viewModel.Books = [.. filteredBooks];
	}
}