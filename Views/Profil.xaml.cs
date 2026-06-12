namespace AllesApp.Views;

public partial class Profil : ContentPage
{
	public Profil(ViewModels.ProfilViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
