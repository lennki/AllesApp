namespace AllesApp.Views;

public partial class Profil : ContentPage
{
	public Profil(ViewModels.ProfilViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}

	protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is ViewModels.ProfilViewModel viewModel)
        {
            await viewModel.InitializeAsync();
        }
    }
}
