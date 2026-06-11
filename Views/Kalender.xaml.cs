namespace AllesApp.Views;

public partial class Kalender : ContentPage
{
    public Kalender(ViewModels.KalenderViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}