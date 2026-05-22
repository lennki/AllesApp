using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using AllesApp.Models;

namespace AllesApp.ViewModels
{
    public class ProfilViewModel : INotifyPropertyChanged
    {
        private UserProfile _userProfile;

        private bool _isOwnProfile;
        public bool IsOwnProfile
        {
            get => _isOwnProfile;
            set { _isOwnProfile = value; OnPropertyChanged(); }
        }

        private bool _isFreundeSichtbar;
        public bool IsFreundeSichtbar
        {
            get => _isFreundeSichtbar;
            set { _isFreundeSichtbar = value; OnPropertyChanged(); }
        }

        public ObservableCollection<UserProfile> Freunde { get; set; }
        public ICommand FreundAusgewaehltCommand { get; }
        public ICommand ToggleFreundeCommand { get; }
        public ICommand ZurueckCommand { get; }

        public ProfilViewModel() : this(CreateEigeneDaten(), true)
        {
        }

        public ProfilViewModel(UserProfile userProfile, bool isOwnProfile)
        {
            _userProfile = userProfile;
            IsOwnProfile = isOwnProfile;

            if (IsOwnProfile)
            {
                Freunde = new ObservableCollection<UserProfile>
                {
                    new UserProfile { ProfilePicture = "dotnet_bot.png", Name = "Anna Schulze", Description = "Beste Freundin", Email = "anna@example.com", Location = "Berlin", DateOfBirth = new DateTime(1995, 5, 20) },
                    new UserProfile { ProfilePicture = "dotnet_bot.png", Name = "Peter Müller", Description = "App-Genie", Email = "peter@example.com", Location = "Wien", DateOfBirth = new DateTime(1993, 8, 15) }
                };
            }
            else
            {
                Freunde = new ObservableCollection<UserProfile>();
            }

            FreundAusgewaehltCommand = new Command<UserProfile>(async (freund) => 
            {
                if (freund != null)
                {
                    var freundVm = new ProfilViewModel(freund, false);
                    await Application.Current.MainPage.Navigation.PushAsync(new Views.Profil(freundVm));
                }
            });

            ToggleFreundeCommand = new Command(() => IsFreundeSichtbar = !IsFreundeSichtbar);

            ZurueckCommand = new Command(async () => 
            {
                await Application.Current.MainPage.Navigation.PopAsync();
            });
        }

        private static UserProfile CreateEigeneDaten()
        {
            return new UserProfile
            {
                ProfilePicture = "dotnet_bot.png",
                Name = "Max Mustermann",
                Description = "Hallo, ich bin ein begeisterter .NET MAUI Entwickler und liebe es, mobile Apps zu bauen.",
                Email = "max.mustermann@example.com",
                Location = "München, Deutschland",
                DateOfBirth = new DateTime(1990, 1, 1)
            };
        }

        public string Profilbild
        {
            get => _userProfile.ProfilePicture;
            set 
            { 
                if (_userProfile.ProfilePicture != value)
                {
                    _userProfile.ProfilePicture = value; 
                    OnPropertyChanged(); 
                }
            }
        }

        public string Name
        {
            get => _userProfile.Name;
            set 
            { 
                if (_userProfile.Name != value)
                {
                    _userProfile.Name = value; 
                    OnPropertyChanged(); 
                }
            }
        }

        public string Beschreibung
        {
            get => _userProfile.Description;
            set 
            { 
                if (_userProfile.Description != value)
                {
                    _userProfile.Description = value; 
                    OnPropertyChanged(); 
                }
            }
        }

        public string Email
        {
            get => _userProfile.Email;
            set 
            { 
                if (_userProfile.Email != value)
                {
                    _userProfile.Email = value; 
                    OnPropertyChanged(); 
                }
            }
        }

        public string Standort
        {
            get => _userProfile.Location;
            set 
            { 
                if (_userProfile.Location != value)
                {
                    _userProfile.Location = value; 
                    OnPropertyChanged(); 
                }
            }
        }

        public DateTime Geburtstag
        {
            get => _userProfile.DateOfBirth;
            set 
            { 
                if (_userProfile.DateOfBirth != value)
                {
                    _userProfile.DateOfBirth = value; 
                    OnPropertyChanged(); 
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}


