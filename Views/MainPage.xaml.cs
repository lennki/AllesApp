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
}