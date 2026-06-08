using System;
using Microsoft.Maui.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace AllesApp;

public partial class App : Application
{
    // Statischer Zugriff auf den DI-Container (Variante A)
    public static IServiceProvider Services { get; private set; }

    public App()
    {
        InitializeComponent();
    }

    // MAUI injiziert den IServiceProvider beim Erstellen der App
    // Damit Application.Servises in Views/ViewModels verfügbar ist, muss dieser Konstruktor verwendet werden
    public App(IServiceProvider services) : this()
    {
        Services = services;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    }
}