using Microsoft.Extensions.DependencyInjection;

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

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is ViewModels.ChatViewModel vm)
        {
            try
            {
                await vm.StartPollingAsync();
            }
            catch
            {
            }
        }
    }

    protected override async void OnDisappearing()
    {
        if (BindingContext is ViewModels.ChatViewModel vm)
        {
            await vm.StopRealtimeAsync();
        }

        base.OnDisappearing();
    }
}