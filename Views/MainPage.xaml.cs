using AllesApp.Helpers;
using AllesApp.Models;
using AllesApp.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls;
using System;

namespace AllesApp;

public partial class MainPage : ContentPage
{
    public MainPage(MainPageViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is MainPageViewModel vm)
        {
            await vm.LoadNextCalendarEventAsync();
            await vm.LoadTodaysTasksAsync();
            await vm.LoadUnreadChatMessagesAsync();
            _ = vm.StartPollingAsync();
        }
    }
    protected override async void OnDisappearing()
    {
        base.OnDisappearing();

        if (BindingContext is MainPageViewModel vm)
        {
            await vm.StopPollingAsync();
        }
    }
    private async void CheckBox_CheckedComplete(object sender, CheckedChangedEventArgs e)
    {
        if (sender is CheckBox checkbox &&
            checkbox.BindingContext is TaskItem task)
        {
            task.IsCompleted = e.Value;

            await ((MainPageViewModel)BindingContext)
                .UpdateTaskStatusAsync(task);
        }
    }
}