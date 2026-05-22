namespace AllesApp.Views;

public partial class Profil : ContentPage
{
	public Profil()
	{
		InitializeComponent();
		BindingContext = new ViewModels.ProfilViewModel();
	}

	public Profil(ViewModels.ProfilViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
