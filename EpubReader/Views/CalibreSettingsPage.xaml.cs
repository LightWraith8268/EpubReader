namespace EpubReader.Views;

public partial class CalibreSettingsPage : Popup
{
	CalibreSettingsPageViewModel viewModel => (CalibreSettingsPageViewModel)BindingContext;

	public CalibreSettingsPage(CalibreSettingsPageViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}

	async void CurrentPage_Loaded(object? sender, EventArgs? e)
	{
		await viewModel.LoadLibrariesCommand.ExecuteAsync(null);
	}
}
