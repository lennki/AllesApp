using System;
using Microsoft.Maui.Controls;
using Microsoft.Extensions.DependencyInjection;
using AllesApp.ViewModels;

namespace AllesApp;

public partial class MainPage : ContentPage
{
    int count = 0;

    public MainPage()
    {
        InitializeComponent();

        // BindingContext über DI (falls registriert), sonst Fallback
        BindingContext = App.Services?.GetService<MainPageViewModel>() ?? new MainPageViewModel();
    }

    private void OnCounterClicked(object? sender, EventArgs e)
    {
        count++;

        if (count == 1)
            CounterBtn.Text = $"Clicked {count} time";
        else
            CounterBtn.Text = $"Clicked {count} times";

        SemanticScreenReader.Announce(CounterBtn.Text);
    }
}