using AllesApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AllesApp.Services;

namespace AllesApp.ViewModels
{
    public partial class LoginViewModel : ObservableObject
    {
        private readonly ILoginService _loginService;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotLoading))]
        private bool _isLoading;

        [ObservableProperty]
        private string _username;

        [ObservableProperty]
        private string _password;

        public bool IsNotLoading => !_isLoading;

        public LoginViewModel(ILoginService loginService)
        {
            _loginService = loginService;
        }

        [RelayCommand]
        private async Task LoginAsync()
        {
            if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
            {
                await Shell.Current.DisplayAlert("Fehler", "Benutzername und Passwort sind erforderlich.", "OK");
                return;
            }

            IsLoading = true;
            try
            {
                bool loginSuccess = await _loginService.LoginAsync(Username, Password);
                if (loginSuccess)
                {
                    // Bei Erfolg: Navigieren Sie "zurück" (".."), 
                    // um die modale Login-Seite zu schließen und zur Haupt-App zurückzukehren.
                    await Shell.Current.GoToAsync($"//{nameof(MainPage)}");
                }
                else
                {
                    await Shell.Current.DisplayAlert("Fehler", "Ungültiger Benutzername oder Passwort.", "OK");
                }
            }
            catch (Exception ex)
            {
                // Fehler bei der Anmeldung behandeln, z.B. Netzwerkprobleme.
                await Application.Current.MainPage.DisplayAlert("Fehler", $"Bei der Anmeldung ist ein Fehler aufgetreten: {ex.Message}", "OK");
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}