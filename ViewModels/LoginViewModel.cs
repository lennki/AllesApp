using AllesApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;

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
                    // Nach erfolgreichem Login direkt zur ToDo-Liste navigieren (MVVM-Flow)
                    // Habe ich zum testen hinzugefügt kann aber wieder rückgängig gemacht werden sodass es zu einer anderen Seite navigiert, z.B. Standartseite
                    await Shell.Current.GoToAsync("//ToDoListe");
                }
                else
                {
                    await Shell.Current.DisplayAlert("Fehler", "Ungültiger Benutzername oder Passwort.", "OK");
                }
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Fehler", $"Bei der Anmeldung ist ein Fehler aufgetreten: {ex.Message}", "OK");
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}