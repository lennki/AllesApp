using AllesApp.Views;

namespace AllesApp;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Registriert die Routen, falls noch nicht geschehen.
        // Es ist sicher, dies mehrmals aufzurufen.
        Routing.RegisterRoute(nameof(Login), typeof(Login));
        Routing.RegisterRoute("Einstellungen", typeof(Views.Einstellungen));
        Routing.RegisterRoute("Kalender", typeof(Views.Kalender));
        Routing.RegisterRoute("Karte", typeof(Views.Karte));
        Routing.RegisterRoute("Chat", typeof(Views.Chat));
        Routing.RegisterRoute("AIChat", typeof(Views.AIChat));
        Routing.RegisterRoute("ToDoListe", typeof(Views.ToDoListe));
        Routing.RegisterRoute("Profil", typeof(Views.Profil));
    }

    // Diese Methode wird aufgerufen, sobald die Haupt-App-Oberfläche bereit ist.
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Navigiert sofort zur Login-Seite als modale Seite.
        // Dieser Aufruf stellt sicher, dass die Login-Seite über allem anderen liegt.
      // await Shell.Current.GoToAsync($"//{nameof(Login)}");
    }
}