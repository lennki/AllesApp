namespace AllesApp.Views;

public partial class Chat : ContentPage
{
    public Chat()
    {
        InitializeComponent();
        BindingContext = App.Services.GetService<ViewModels.ChatViewModel>();
    }

    public Chat(ViewModels.ChatViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}