namespace AllesApp.Views;

public partial class Chat : ContentPage
{
	public Chat()
	{
		InitializeComponent();
	}

	public Chat(ViewModels.ChatViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}