using AllesApp.ViewModels;

namespace AllesApp.Views;

public partial class Karte : ContentPage
{
	public Karte(KarteViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}