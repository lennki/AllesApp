using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using AllesApp.Models;
using AllesApp.Services;
using AllesApp.Services.Supabase;

namespace AllesApp.ViewModels
{
    public class ProfilViewModel : INotifyPropertyChanged
    {
        private readonly SupabaseUserProfileService? _profileService;
        private readonly SupabaseAuthService? _authService;
        private readonly IFriendRequestService? _friendRequestService;
        private readonly IFriendService? _friendService;

        // local UI-backed fields (keep existing design bindings)
        private string _profilbild;
        private string _name;
        private string _beschreibung;
        private string _standort;
        private DateTime _geburtstag;
        private bool _isBusy;
        private string _userId;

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

        // Fields bound to the form
        public string UserId
        {
            get => _userId;
            set { _userId = value; OnPropertyChanged(); }
        }

        private string _username;

        private string _displayName;
        private string _email;
        private string _avatarUrl;
        private bool _isLocalOnlyProp;

        public string Username
        {
            get => _username;
            set { _username = value; OnPropertyChanged(); UpdateCanSave(); }
        }

        public string DisplayName
        {
            get => _displayName;
            set { _displayName = value; OnPropertyChanged(); UpdateCanSave(); }
        }

        public string Email
        {
            get => _email;
            set { _email = value; OnPropertyChanged(); UpdateCanSave(); }
        }

        public string AvatarUrl
        {
            get => _avatarUrl;
            set { _avatarUrl = value; OnPropertyChanged(); UpdateCanSave(); }
        }

        public bool IsLocalOnly
        {
            get => _isLocalOnlyProp;
            set { _isLocalOnlyProp = value; OnPropertyChanged(); }
        }

        public string Profilbild
        {
            get => _profilbild;
            set { _profilbild = value; OnPropertyChanged(); UpdateCanSave(); }
        }

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); UpdateCanSave(); }
        }

        public string Beschreibung
        {
            get => _beschreibung;
            set { _beschreibung = value; OnPropertyChanged(); UpdateCanSave(); }
        }

        public string Standort
        {
            get => _standort;
            set { _standort = value; OnPropertyChanged(); UpdateCanSave(); }
        }

        public DateTime Geburtstag
        {
            get => _geburtstag;
            set { _geburtstag = value; OnPropertyChanged(); UpdateCanSave(); }
        }

        public bool IsBusy
        {
            get => _isBusy;
            set { _isBusy = value; OnPropertyChanged(); UpdateCanSave(); }
        }

        private string _statusMessage;
        private string _statusColor = "Black";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        public string StatusColor
        {
            get => _statusColor;
            set { _statusColor = value; OnPropertyChanged(); }
        }

        private bool _isAddFriendsVisible;

        public bool IsAddFriendsVisible
        {
            get => _isAddFriendsVisible;
            set
            {
                _isAddFriendsVisible = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<UserProfile> AlleUser { get; set; }
        public ObservableCollection<FriendRequest> Freundschaftsanfragen { get; set; }

        public ICommand SaveCommand { get; set; }
        public ICommand LoadCommand { get; set; }
        public ICommand FreundeHinzufuegenCommand { get; set; }
        public ICommand FreundschaftsanfrageSendenCommand { get; set; }
        public ICommand AnfrageAnnehmenCommand { get; set; }
        public ICommand AnfrageAblehnenCommand { get; set; }

        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                // System.Net.MailAddress allows "user@host" without a TLD
                // We add an extra regex check for basic "name@domain.tld" structure
                if (addr.Address != email) return false;

                return System.Text.RegularExpressions.Regex.IsMatch(email, 
                    @"^[^@\s]+@[^@\s]+\.[^@\s]+$", 
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        public bool CanSave => !IsBusy && IsValidEmail(Email);

        public ObservableCollection<UserProfile> Freunde { get; set; }
        
        public ICommand FreundAusgewaehltCommand { get; set; }
        public ICommand ToggleFreundeCommand { get; set; }
        public ICommand ZurueckCommand { get; set; }

        public ProfilViewModel()
        {
            InitializeDefaults();
        }

        public ProfilViewModel(SupabaseUserProfileService profileService, SupabaseAuthService authService, IFriendRequestService friendRequestService, IFriendService friendService)
        {
            _profileService = profileService;
            _authService = authService;
            _friendRequestService = friendRequestService;
            _friendService = friendService;
            InitializeDefaults();
        }

        private void InitializeDefaults()
        {
            IsOwnProfile = true;
            Freunde = new ObservableCollection<UserProfile>();
            AlleUser = new ObservableCollection<UserProfile>();

            Freundschaftsanfragen =
                new ObservableCollection<FriendRequest>();

            // default sample values
            Username = "maxmustermann";
            DisplayName = "Max Mustermann";
            Email = "max.mustermann@example.com";
            AvatarUrl = "dotnet_bot.png";
            Profilbild = "dotnet_bot.png";
            Name = "Max Mustermann";
            Beschreibung = "Hallo, ich bin ein begeisterter .NET MAUI Entwickler und liebe es, mobile Apps zu bauen.";
            Standort = "München, Deutschland";
            Geburtstag = new DateTime(1990,1,1);

            SaveCommand = new Command(async () => await SaveAsync(), () => CanSave);
            LoadCommand = new Command(async () => await LoadAsync());

            FreundAusgewaehltCommand = new Command<UserProfile>(async (freund) =>
            {
                if (freund == null)
                    return;

                var vm = IPlatformApplication.Current.Services.GetRequiredService<ProfilViewModel>();

                vm.IsOwnProfile = false;
                vm.UserId = freund.UserId.ToString();

                await vm.LoadAsync();

                var page = new Views.Profil(vm);

                await Application.Current.MainPage.Navigation.PushAsync(page);

                //if (freund != null)
                //{
                //    var profilePage = IPlatformApplication.Current.Services.GetRequiredService<Views.Profil>();
                //    await Application.Current.MainPage.Navigation.PushAsync(profilePage);
                //}
            });

            FreundeHinzufuegenCommand =
                new Command(() =>
            {
                IsAddFriendsVisible =
                    !IsAddFriendsVisible;
            });

            FreundschaftsanfrageSendenCommand =
            new Command<UserProfile>(async user =>
            {
                if (user == null)
                    return;

                var request = new FriendRequest
                {
                    SenderId = Guid.Parse(UserId),
                    ReceiverId = user.UserId,
                    Status = "pending"
                };

                await _friendRequestService.AddAsync(request);

                await Application.Current.MainPage.DisplayAlert(
                    "Freundschaft",
                    $"Anfrage an {user.DisplayName} gesendet.",
                    "OK");
            });

            AnfrageAnnehmenCommand =
            new Command<FriendRequest>(async request =>
            {
                request.Status = "accepted";

                await _friendRequestService
                    .UpdateAsync(
                        request.Id,
                        request);

                var currentUserId = Guid.Parse(await _authService.GetCurrentUserIdAsync());

                await _friendService.AddAsync(
                    new Friend
                    {
                        UserId = currentUserId,
                        FriendId = request.SenderId
                    });

                Console.WriteLine("new Friend created");

                Freundschaftsanfragen.Remove(request);

                await LoadFriendsAsync();
                Console.WriteLine("Fertig");
            });

            AnfrageAblehnenCommand =
            new Command<FriendRequest>(async request =>
            {
                request.Status = "rejected";

                await _friendRequestService
                    .UpdateAsync(
                        request.Id,
                        request);

                Freundschaftsanfragen.Remove(request);
            });

            ToggleFreundeCommand = new Command(() => IsFreundeSichtbar = !IsFreundeSichtbar);

            ZurueckCommand = new Command(async () =>
            {
                await Application.Current.MainPage.Navigation.PopAsync();
            });

            // If we have an auth service, try to load our own profile
            if (_authService != null)
            {
                Task.Run(async () => 
                {
                    try
                    {
                        var curId = await _authService.GetCurrentUserIdAsync();
                        if (!string.IsNullOrWhiteSpace(curId) && Guid.TryParse(curId, out _))
                        {
                            UserId = curId;
                            MainThread.BeginInvokeOnMainThread(async () => 
                            {
                                await LoadAsync();
                            });
                        }
                    }
                    catch (Exception) { /* ignore */ }
                });
            }
        }

        private void UpdateCanSave()
        {
            // update the CanExecute state of SaveCommand
            if (SaveCommand is Command c)
            {
                c.ChangeCanExecute();
            }
            OnPropertyChanged(nameof(CanSave));
        }

        //private async System.Threading.Tasks.Task LoadAllUsersAsync()
        //{
        //    if (_profileService == null)
        //        return;

        //    try
        //    {
        //        var users = await _profileService.GetAllAsync();

        //        MainThread.BeginInvokeOnMainThread(() =>
        //        {
        //            AlleUser.Clear();
        //            foreach (var user in users)
        //            {
        //                AlleUser.Add(user);
        //            }
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        StatusMessage = "Fehler beim Laden der Benutzerliste: " + ex.Message;
        //        StatusColor = "Red";
        //    }
        //}
        private async System.Threading.Tasks.Task SaveAsync()
        {
            if (_profileService == null)
            {
                await Application.Current.MainPage.DisplayAlert("Fehler", "Supabase service not available.", "OK");
                return;
            }

            Guid id = Guid.Empty;
            var isNew = string.IsNullOrWhiteSpace(UserId) || !Guid.TryParse(UserId, out id);

            // If authenticated, use the auth user's id as user_id to satisfy FK to auth.users
            if (_authService != null)
            {
                var cur = await _authService.GetCurrentUserIdAsync();
                if (!string.IsNullOrWhiteSpace(cur) && Guid.TryParse(cur, out var parsed))
                {
                    id = parsed;
                    isNew = false;
                }
            }
            if (isNew) id = Guid.NewGuid();

            // basic validation and normalization
            if (!IsValidEmail(Email))
            {
                StatusMessage = "Email ist erforderlich und muss ein gültiges Format haben.";
                StatusColor = "Red";
                return;
            }

            var username = string.IsNullOrWhiteSpace(Username) ? (Name?.Replace(" ", "").ToLowerInvariant() ?? $"user{Guid.NewGuid():N}") : Username.Trim();
            var displayName = Name?.Trim();

            var model = new UserProfile
            {
                UserId = id,
                Username = username,
                DisplayName = displayName,
                Email = Email.Trim(),
                AvatarUrl = string.IsNullOrWhiteSpace(Profilbild) ? null : Profilbild.Trim(), // Match UI binding to DB model
                Bio = Beschreibung?.Trim(),
                Location = Standort?.Trim(),
                Birthday = Geburtstag,
                IsLocalOnly = IsLocalOnly
            };

            IsBusy = true;
            StatusMessage = string.Empty;
            try
            {
                UserProfile saved;
                if (isNew)
                {
                    saved = await _profileService.AddAsync(model);
                }
                else
                {
                    saved = await _profileService.UpdateAsync(id, model);
                }

                UserId = saved.UserId.ToString();
                StatusMessage = "Profil gespeichert.";
                StatusColor = "Green";
                await LoadPotentialFriendsAsync();
            }
            catch (Exception ex)
            {
                StatusMessage = "Fehler beim Speichern: " + ex.Message + Environment.NewLine + ex.ToString();
                StatusColor = "Red";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LoadAsync()
        {
            if (_profileService == null)
            {
                await Application.Current.MainPage.DisplayAlert("Fehler", "Supabase service not available.", "OK");
                return;
            }

            // If we have an auth service, make sure we use the current user's ID to load if possible.
            if (_profileService != null)
            {
                //System.Threading.Tasks.Task.Run(async () =>
                //{
                //    await LoadAllUsersAsync();
                //});
            }
            // This overrides any local static ID for the signed-in user.
            if(_authService == null || _profileService == null)
            {
                return;
            }

            var curId = await _authService.GetCurrentUserIdAsync();

            if(!Guid.TryParse(curId, out var parsedId))
            {
                return;
            }

            UserId = UserId.ToString();
            IsOwnProfile = true;

            await LoadAsync();

            //if (_authService != null && IsOwnProfile)
            //{
            //    try
            //    {
            //        var curId = await _authService.GetCurrentUserIdAsync();
            //        if (!string.IsNullOrWhiteSpace(curId)/* && Guid.TryParse(curId, out _)*/)
            //        {
            //            UserId = curId;
            //        }
            //    }
            //    catch { /* ignored */ }
            //}

            if (string.IsNullOrWhiteSpace(UserId) || !Guid.TryParse(UserId, out var id))
            {
                await Application.Current.MainPage.DisplayAlert("Fehler", "Bitte gültige User Id eingeben oder sich anmelden.", "OK");
                return;
            }

            IsBusy = true;
            StatusMessage = string.Empty;
            try
            {
                var loaded = await _profileService.GetAsync(id);
                if (loaded == null)
                {
                    StatusMessage = "Kein Profil mit dieser Id gefunden.";
                    StatusColor = "Red";
                    return;
                }

                Username = loaded.Username;
                DisplayName = loaded.DisplayName;
                Email = loaded.Email;
                AvatarUrl = loaded.AvatarUrl;
                IsLocalOnly = loaded.IsLocalOnly;

                // Bind mapped properties that match the UI Fields
                Name = loaded.DisplayName;
                Profilbild = loaded.AvatarUrl;
                Beschreibung = loaded.Bio;
                Standort = loaded.Location;
                Geburtstag = loaded.Birthday ?? DateTime.Today;

                StatusMessage = string.Empty; // clear any previous message without showing 'Profil geladen'
                StatusColor = "Green";
                OnPropertyChanged(null);
                UpdateCanSave();

                //await LoadAllUsersAsync();
                await LoadFriendRequestsAsync();
                await LoadFriendsAsync();
                await LoadPotentialFriendsAsync();
            }
            catch (Exception ex)
            {
                StatusMessage = "Fehler beim Laden: " + ex.Message + Environment.NewLine + ex.ToString();
                StatusColor = "Red";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LoadFriendRequestsAsync()
        {
            if (_friendRequestService == null)
                return;

            var requests =
                await _friendRequestService.GetAllAsync();

            Freundschaftsanfragen.Clear();

            foreach (var request in requests)
            {
                if (request.ReceiverId != Guid.Parse(UserId))
                    continue;

                if (request.Status != "pending")
                    continue;

                var sender =
                    await _profileService.GetAsync(
                        request.SenderId);

                request.SenderName =
                    sender?.DisplayName ??
                    sender?.Username ??
                    "Unbekannt";

                Freundschaftsanfragen.Add(request);
            }
        }

        private async Task LoadFriendsAsync()
        {
            if (_friendService == null)
                return;

            Freunde.Clear();

            var allFriends =
                await _friendService.GetAllAsync();

            Console.WriteLine("Alle Freunde geladen.");

            var currentUserId =
                Guid.Parse(UserId);

            foreach (var relation in allFriends)
            {
                if (relation.UserId != currentUserId)
                    continue;

                var profile =
                    await _profileService.GetAsync(
                        relation.FriendId);

                if (profile != null)
                    Freunde.Add(profile);
            }
        }

        private async Task LoadPotentialFriendsAsync()
        {
            if (_profileService == null || _authService == null)
                return;

            var myId = Guid.Parse(await _authService.GetCurrentUserIdAsync());

            var allUsers = await _profileService.GetAllAsync();

            var friends = await _friendService.GetFriendsAsync(myId);
            var requests = await _friendRequestService.GetIncomingRequestsAsync(myId);

            var friendIds = friends.Select(f => f.UserId);

            var requestIds = requests
                .Select(r => r.SenderId == myId ? r.ReceiverId : r.SenderId);

            var exclude = new HashSet<Guid>();
            exclude.Add(myId);

            foreach (var id in friendIds)
                exclude.Add(id);

            foreach (var id in requestIds)
                exclude.Add(id);

            var filtered = allUsers
                .Where(u => !exclude.Contains(u.UserId))
                .ToList();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                AlleUser.Clear();

                foreach (var u in filtered)
                    AlleUser.Add(u);
            });
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}


