using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using Microsoft.Maui.Controls;
using AllesApp.Models;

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

    private void FriendMenuButton_Clicked(object sender, EventArgs e)
    {
        FriendMenuOverlay.IsVisible = !FriendMenuOverlay.IsVisible;
    }

    private void FriendMenuBackground_Tapped(object sender, EventArgs e)
    {
        FriendMenuOverlay.IsVisible = false;
    }

    private void FriendMenu_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var selected = e.CurrentSelection?.FirstOrDefault() as ViewModels.FriendChoice;
        if (selected != null && BindingContext is ViewModels.ChatViewModel vm)
        {
            vm.SelectedFriend = selected;
        }

        // hide overlay and clear selection
        FriendMenuOverlay.IsVisible = false;
        if (sender is CollectionView cv)
        {
            cv.SelectedItem = null;
        }
    }
}