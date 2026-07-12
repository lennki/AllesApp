using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Net.Http;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Storage;
using AllesApp.Models;
using AllesApp.Services;
using AllesApp.Services.ChatEncryption;
using AllesApp.Services.Supabase;

namespace AllesApp.ViewModels
{
    public class ProfilViewModel : INotifyPropertyChanged
    {
        private readonly SupabaseUserProfileService? _profileService;
        private readonly SupabaseAuthService? _authService;
        private readonly SupabaseFriendRequestService? _friendRequestService;
        private readonly SupabaseFriendService? _friendService;
        private readonly IChatKeyService? _chatKeyService;
        private readonly SupabaseClient? _supabaseClient;
        private readonly IImageLoadingService? _imageLoadingService;

        // local UI-backed fields (keep existing design bindings)
        private string _profilbild;
        private ImageSource _profilbildSource;
        private string _name;
        private string _beschreibung;
        private string _standort;
        private DateTime _geburtstag;
        private bool _isBusy;
        private string _userId;
        private bool _suppressDirtyTracking;
        private bool _hasUnsavedChanges;

        private bool _isOwnProfile;
        public bool IsOwnProfile
        {
            get => _isOwnProfile;
            set
            {
                _isOwnProfile = value;
                OnPropertyChanged();
                if (ProfilbildAendernCommand is Command c)
                {
                    c.ChangeCanExecute();
                }
            }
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
            set { SetField(ref _isLocalOnlyProp, value); }
        }

        public string Profilbild
        {
            get => _profilbild;
            set { SetField(ref _profilbild, value); }
        }

        public ImageSource ProfilbildSource
        {
            get => _profilbildSource;
            set { SetField(ref _profilbildSource, value); }
        }

        public string Name
        {
            get => _name;
            set { SetField(ref _name, value); }
        }

        public string Beschreibung
        {
            get => _beschreibung;
            set { SetField(ref _beschreibung, value); }
        }

        public string Standort
        {
            get => _standort;
            set { SetField(ref _standort, value); }
        }

        public DateTime Geburtstag
        {
            get => _geburtstag;
            set { SetField(ref _geburtstag, value); }
        }

        public bool IsBusy
        {
            get => _isBusy;
            set { _isBusy = value; OnPropertyChanged(); UpdateCanSave(); }
        }

        public bool HasUnsavedChanges
        {
            get => _hasUnsavedChanges;
            private set { _hasUnsavedChanges = value; OnPropertyChanged(); }
        }

        private string _statusMessage;
        private string _statusColor = "Black";
        private string _originalUsername = string.Empty;
        private string _originalDisplayName = string.Empty;
        private string _originalEmail = string.Empty;
        private string _originalAvatarUrl = string.Empty;
        private string _originalProfilbild = string.Empty;
        private string _originalName = string.Empty;
        private string _originalBeschreibung = string.Empty;
        private string _originalStandort = string.Empty;
        private DateTime _originalGeburtstag;
        private bool _originalIsLocalOnly;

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
        public ICommand ProfilbildAendernCommand { get; set; }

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
        public ICommand LogoutCommand { get; set; }

        public ProfilViewModel()
        {
            _imageLoadingService = null;
            InitializeDefaults();
        }

        public ProfilViewModel(SupabaseUserProfileService profileService, SupabaseAuthService authService, SupabaseFriendRequestService friendRequestService, SupabaseFriendService friendService, IChatKeyService? chatKeyService = null)
        {
            _profileService = profileService;
            _authService = authService;
            _friendRequestService = friendRequestService;
            _friendService = friendService;
            _chatKeyService = chatKeyService;
            _supabaseClient = GetSupabaseClient();
            _imageLoadingService = IPlatformApplication.Current?.Services.GetService<IImageLoadingService>();
            InitializeDefaults();
        }

        public async Task InitializeAsync()
        {
            if (_authService == null)
            {
                return;
            }

            if (IsOwnProfile)
            {
                var curId = await _authService.GetCurrentUserIdAsync();
                if (!string.IsNullOrWhiteSpace(curId))
                {
                    UserId = curId;
                }
            }
            else if (string.IsNullOrWhiteSpace(UserId))
            {
                var curId = await _authService.GetCurrentUserIdAsync();
                if (!string.IsNullOrWhiteSpace(curId))
                {
                    UserId = curId;
                }
            }

            await LoadAsync();
        }

        private void InitializeDefaults()
        {
            //_suppressDirtyTracking = true;
            IsOwnProfile = true;
            Freunde = new ObservableCollection<UserProfile>();
            AlleUser = new ObservableCollection<UserProfile>();

            Freundschaftsanfragen =
                new ObservableCollection<FriendRequest>();

            // default sample values
            Username = "";
            DisplayName = "";
            Email = "";
            AvatarUrl = "";
            Profilbild = "";
            ProfilbildSource = null;
            Name = "";
            Beschreibung = "";
            Standort = "";
            Geburtstag = DateTime.Today;
            IsLocalOnly = false;
            CaptureOriginalValues();
            HasUnsavedChanges = false;
            _suppressDirtyTracking = false;

            SaveCommand = new Command(async () => await SaveAsync(), () => CanSave);
            LoadCommand = new Command(async () => await LoadAsync());

            FreundAusgewaehltCommand = new Command<UserProfile>(async (freund) =>
            {
                if (freund == null)
                    return;

                var vm = IPlatformApplication.Current.Services.GetRequiredService<ProfilViewModel>();

                vm.IsOwnProfile = false;
                vm.UserId = freund.UserId.ToString();
                vm.Name = freund.DisplayName ?? string.Empty;
                vm.Username = freund.Username ?? string.Empty;
                vm.Email = freund.Email ?? string.Empty;
                vm.Profilbild = BuildAvatarDisplayUrl(freund.AvatarUrl);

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

                if (IsAddFriendsVisible)
                {
                    IsFreundeSichtbar = false;
                }
            });

            FreundschaftsanfrageSendenCommand =
            new Command<UserProfile>(async user =>
            {
                if (user == null || _authService == null || _friendRequestService == null)
                    return;

                var currentUserIdText = await _authService.GetCurrentUserIdAsync();
                if (!Guid.TryParse(currentUserIdText, out var currentUserId))
                {
                    await Application.Current.MainPage.DisplayAlert("Fehler", "Bitte erneut anmelden, um eine Freundschaftsanfrage zu senden.", "OK");
                    return;
                }

                var request = new FriendRequest
                {
                    SenderId = currentUserId,
                    ReceiverId = user.UserId,
                    Status = "pending"
                };

                await _friendRequestService.AddAsync(request);

                await LoadPotentialFriendsAsync();

                await Application.Current.MainPage.DisplayAlert(
                    "Freundschaft",
                    $"Anfrage an {user.DisplayName} gesendet.",
                    "OK");
            });

            AnfrageAnnehmenCommand =
            new Command<FriendRequest>(async request =>
            {
                if (_friendRequestService == null || _authService == null || _friendService == null)
                    return;

                var currentUserIdText = await _authService.GetCurrentUserIdAsync();
                if (!Guid.TryParse(currentUserIdText, out var currentUserId))
                {
                    await Application.Current.MainPage.DisplayAlert("Fehler", "Bitte erneut anmelden, um Freundschaftsanfragen zu verarbeiten.", "OK");
                    return;
                }

                await _friendRequestService.AcceptRequestAsync(request.Id);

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
                if (_friendRequestService == null)
                    return;

                await _friendRequestService.RejectRequestAsync(request.Id);

                Freundschaftsanfragen.Remove(request);
            });

            ProfilbildAendernCommand = new Command(async () => await ChangeProfilbildAsync(), () => IsOwnProfile);

            ToggleFreundeCommand = new Command(() =>
            {
                IsFreundeSichtbar = !IsFreundeSichtbar;

                if (IsFreundeSichtbar)
                {
                    IsAddFriendsVisible = false;
                }
            });

            ZurueckCommand = new Command(async () =>
            {
                await Application.Current.MainPage.Navigation.PopAsync();
            });

            LogoutCommand = new Command(async () => await LogoutAsync());

            // If we have an auth service, try to load our own profile
            if (_authService == null || _profileService == null)
            {
                return;
            }

            //var curId = await _authService.GetCurrentUserIdAsync();
            //if(!Guid.TryParse(curId, out var userId))
            //{
            //    return;
            //}

            //UserId = userId.ToString();
            //IsOwnProfile = true;

            //await LoadAsync();
        }

        private async Task ChangeProfilbildAsync()
        {
            if (_profileService == null)
                return;

            if (!IsOwnProfile)
                return;

            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Profilbild auswählen",
                FileTypes = FilePickerFileType.Images
            });

            if (file == null)
                return;

            if (!Guid.TryParse(UserId, out var userId))
                return;

            await MainThread.InvokeOnMainThreadAsync(() => IsBusy = true);
            try
            {
                if (!string.IsNullOrWhiteSpace(file.FullPath))
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        Profilbild = file.FullPath;
                        ProfilbildSource = new FileImageSource { File = file.FullPath };
                    });
                }

                var fileName = $"{userId:N}_{Guid.NewGuid():N}{Path.GetExtension(file.FileName)}";
                var publicUrl = await UploadAvatarAsync(file, fileName);
                if (string.IsNullOrWhiteSpace(publicUrl))
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        StatusMessage = "Profilbild konnte nicht hochgeladen werden.";
                        StatusColor = "Red";
                    });
                    return;
                }

                var model = new UserProfile
                {
                    UserId = userId,
                    Username = Username,
                    DisplayName = DisplayName,
                    Email = Email,
                    AvatarUrl = publicUrl,
                    Bio = Beschreibung,
                    Location = Standort,
                    Birthday = Geburtstag,
                    IsLocalOnly = IsLocalOnly
                };

                await _profileService.UpdateAsync(userId, model);

                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    AvatarUrl = publicUrl;
                    Profilbild = BuildAvatarDisplayUrl(publicUrl);
                    ProfilbildSource = BuildAvatarDisplayImageSource(publicUrl);
                    OnPropertyChanged(nameof(ProfilbildSource));
                    CaptureOriginalValues();
                    HasUnsavedChanges = false;
                    StatusMessage = "Profilbild aktualisiert.";
                    StatusColor = "Green";
                });
            }
            catch (Exception ex)
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    StatusMessage = "Fehler beim Aktualisieren des Profilbilds: " + ex.Message;
                    StatusColor = "Red";
                });
            }
            finally
            {
                await MainThread.InvokeOnMainThreadAsync(() => IsBusy = false);
            }
        }

        private async Task LogoutAsync()
        {
            if (_authService == null)
                return;

            try
            {
                await _authService.SignOutAsync();

                if (Shell.Current != null)
                {
                    await Shell.Current.GoToAsync("//LoginPage", animate: false);
                }
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Fehler", $"Beim Ausloggen ist ein Fehler aufgetreten: {ex.Message}", "OK");
            }
        }

        private async Task<string?> UploadAvatarAsync(FileResult file, string fileName)
        {
            if (_supabaseClient == null)
                return null;

            var token = _authService == null ? null : await _authService.GetAccessTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new InvalidOperationException("Kein Supabase-Login-Token verfügbar. Bitte erneut anmelden.");
            }

            await using var stream = await file.OpenReadAsync();
            using var memory = await CropToSquareAsync(stream);

            var request = new HttpRequestMessage(HttpMethod.Post, $"/storage/v1/object/avatars/{Uri.EscapeDataString(fileName)}");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var content = new ByteArrayContent(memory.ToArray());
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(GetAvatarContentType(file));
            request.Content = content;
            request.Headers.TryAddWithoutValidation("x-upsert", "true");
            request.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

            var response = await _supabaseClient.Http.SendAsync(request);
            var responseBody = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(responseBody)
                    ? $"Supabase storage upload failed {response.StatusCode}"
                    : $"Supabase storage upload failed {response.StatusCode}: {responseBody}");
            }

            return $"{_supabaseClient.BaseUrl}/storage/v1/object/public/avatars/{Uri.EscapeDataString(fileName)}";
        }

        private async Task<MemoryStream> CropToSquareAsync(Stream source)
        {
            if (_imageLoadingService == null)
            {
                var fallback = new MemoryStream();
                await source.CopyToAsync(fallback);
                fallback.Position = 0;
                return fallback;
            }

            var image = _imageLoadingService.FromStream(source);
            var side = Math.Min(image.Width, image.Height);
            var cropped = image.Resize(side, side, ResizeMode.Bleed, true);

            var output = new MemoryStream();
            cropped.Save(output, ImageFormat.Png);
            output.Position = 0;
            return output;
        }

        private static string GetAvatarContentType(FileResult file)
        {
            if (!string.IsNullOrWhiteSpace(file.ContentType))
            {
                return file.ContentType;
            }

            return Path.GetExtension(file.FileName).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                ".bmp" => "image/bmp",
                ".heic" => "image/heic",
                ".heif" => "image/heif",
                _ => "application/octet-stream"
            };
        }

        private static string BuildAvatarDisplayUrl(string? avatarUrl)
        {
            if (string.IsNullOrWhiteSpace(avatarUrl))
            {
                return string.Empty;
            }

            var separator = avatarUrl.Contains('?') ? "&" : "?";
            return $"{avatarUrl}{separator}v={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
        }

        private static ImageSource? BuildAvatarDisplayImageSource(string? avatarUrl)
        {
            if (string.IsNullOrWhiteSpace(avatarUrl))
            {
                return null;
            }

            return new UriImageSource
            {
                Uri = new Uri(BuildAvatarDisplayUrl(avatarUrl)),
                CachingEnabled = false,
                CacheValidity = TimeSpan.Zero
            };
        }

        private SupabaseClient? GetSupabaseClient()
        {
            try
            {
                return IPlatformApplication.Current?.Services.GetService<SupabaseClient>();
            }
            catch
            {
                return null;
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

        private void CaptureOriginalValues()
        {
            _originalUsername = Username ?? string.Empty;
            _originalDisplayName = DisplayName ?? string.Empty;
            _originalEmail = Email ?? string.Empty;
            _originalAvatarUrl = AvatarUrl ?? string.Empty;
            _originalProfilbild = Profilbild ?? string.Empty;
            _originalName = Name ?? string.Empty;
            _originalBeschreibung = Beschreibung ?? string.Empty;
            _originalStandort = Standort ?? string.Empty;
            _originalGeburtstag = Geburtstag;
            _originalIsLocalOnly = IsLocalOnly;
        }

        private void UpdateDirtyState()
        {
            HasUnsavedChanges =
                !string.Equals(Username ?? string.Empty, _originalUsername, StringComparison.Ordinal) ||
                !string.Equals(DisplayName ?? string.Empty, _originalDisplayName, StringComparison.Ordinal) ||
                !string.Equals(Email ?? string.Empty, _originalEmail, StringComparison.Ordinal) ||
                !string.Equals(AvatarUrl ?? string.Empty, _originalAvatarUrl, StringComparison.Ordinal) ||
                !string.Equals(Profilbild ?? string.Empty, _originalProfilbild, StringComparison.Ordinal) ||
                !string.Equals(Name ?? string.Empty, _originalName, StringComparison.Ordinal) ||
                !string.Equals(Beschreibung ?? string.Empty, _originalBeschreibung, StringComparison.Ordinal) ||
                !string.Equals(Standort ?? string.Empty, _originalStandort, StringComparison.Ordinal) ||
                Geburtstag != _originalGeburtstag ||
                IsLocalOnly != _originalIsLocalOnly;
        }
        public async System.Threading.Tasks.Task<bool> SaveAsync()
        {
            if (_profileService == null)
            {
                await Application.Current.MainPage.DisplayAlert("Fehler", "Supabase service not available.", "OK");
                return false;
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
                return false;
            }

            var username = string.IsNullOrWhiteSpace(Username) ? (Name?.Replace(" ", "").ToLowerInvariant() ?? $"user{Guid.NewGuid():N}") : Username.Trim();
            var displayName = Name?.Trim();

            var model = new UserProfile
            {
                UserId = id,
                Username = username,
                DisplayName = displayName,
                Email = Email.Trim(),
                AvatarUrl = string.IsNullOrWhiteSpace(AvatarUrl)
                    ? (string.IsNullOrWhiteSpace(Profilbild) ? null : Profilbild.Trim())
                    : AvatarUrl.Trim(), // Match UI binding to DB model
                ChatPublicKey = _chatKeyService?.GetPublicKey(),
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
                CaptureOriginalValues();
                HasUnsavedChanges = false;
                await LoadPotentialFriendsAsync();
                return true;
            }
            catch (Exception ex)
            {
                StatusMessage = "Fehler beim Speichern: " + ex.Message + Environment.NewLine + ex.ToString();
                StatusColor = "Red";
                return false;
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
                return;
            }

            if (!Guid.TryParse(UserId, out var id))
            {
                return;
            }

            IsBusy = true;
            StatusMessage = string.Empty;
            try
            {
                _suppressDirtyTracking = true;
                var loaded = await _profileService.GetAsync(id);
                if (loaded == null)
                {
                    StatusMessage = "Kein Profil mit dieser Id gefunden.";
                    StatusColor = "Red";
                    return;
                }

                Username = loaded.Username ?? string.Empty;
                DisplayName = loaded.DisplayName ?? string.Empty;
                Email = loaded.Email ?? string.Empty;
                AvatarUrl = loaded.AvatarUrl ?? string.Empty;
                IsLocalOnly = loaded.IsLocalOnly;
                if (!string.IsNullOrWhiteSpace(loaded.ChatPublicKey) && _chatKeyService != null)
                {
                    // keep the locally generated key as source of truth, but ensure a key exists
                    _ = _chatKeyService.GetPublicKey();
                }

                // Bind mapped properties that match the UI Fields
                Name = loaded.DisplayName ?? string.Empty;
                Profilbild = BuildAvatarDisplayUrl(loaded.AvatarUrl);
                ProfilbildSource = BuildAvatarDisplayImageSource(loaded.AvatarUrl);
                OnPropertyChanged(nameof(ProfilbildSource));
                Beschreibung = loaded.Bio ?? string.Empty;
                Standort = loaded.Location ?? string.Empty;
                Geburtstag = loaded.Birthday ?? DateTime.Today;

                StatusMessage = string.Empty; // clear any previous message without showing 'Profil geladen'
                StatusColor = "Green";
                CaptureOriginalValues();
                HasUnsavedChanges = false;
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
                _suppressDirtyTracking = false;
                IsBusy = false;
            }
        }

        private void SetField<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return;
            }

            field = value;
            OnPropertyChanged();
            UpdateCanSave();

            if (!_suppressDirtyTracking)
            {
                UpdateDirtyState();
            }
        }

        private async Task LoadFriendRequestsAsync()
        {
                if (_friendRequestService == null)
                return;

                if (!Guid.TryParse(UserId, out var currentUserId))
                    return;

            var requests =
                await _friendRequestService.GetIncomingRequestsAsync(currentUserId);

            Freundschaftsanfragen.Clear();

            foreach (var request in requests)
            {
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
            if (_friendService == null || _profileService == null)
                return;

            Freunde.Clear();

            var allFriends =
                await _friendService.GetAllAsync();

            Console.WriteLine("Alle Freunde geladen.");

            if (!Guid.TryParse(UserId, out var currentUserId))
                return;

            foreach (var relation in allFriends)
            {
                Guid otherUserId;

                if(relation.UserId == currentUserId)
                    otherUserId = relation.FriendId;
                else if (relation.FriendId == currentUserId)
                    otherUserId = relation.UserId;
                else
                    continue;

                var profile =
                    await _profileService.GetAsync(otherUserId);

                if (profile != null)
                    Freunde.Add(profile);
            }
        }

        private async Task LoadPotentialFriendsAsync()
        {
            if (_profileService == null || _authService == null)
                return;

            var currentUserIdText = await _authService.GetCurrentUserIdAsync();
            if (!Guid.TryParse(currentUserIdText, out var myId))
                return;

            var allUsers = await _profileService.GetAllAsync();

            var friends = await _friendService.GetFriendsAsync(myId);
            var friendIds = friends.Select(f => f.UserId);

            var requests = _friendRequestService == null
                ? Array.Empty<FriendRequest>()
                : await _friendRequestService.GetAllAsync();

            var pendingRequestIds = requests
                .Where(r => r.Status == "pending" && (r.SenderId == myId || r.ReceiverId == myId))
                .Select(r => r.SenderId == myId ? r.ReceiverId : r.SenderId);

            var exclude = new HashSet<Guid>();
            exclude.Add(myId);

            foreach (var id in friendIds)
                exclude.Add(id);

            foreach (var id in pendingRequestIds)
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


