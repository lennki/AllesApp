using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using AllesApp.Models;
using AllesApp.Services.Chat;
using AllesApp.Services.ChatEncryption;
using AllesApp.Services.Supabase;

namespace AllesApp.ViewModels
{
    public class ChatViewModel : INotifyPropertyChanged
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(3);

        private readonly ChatService _chatService;
        private readonly SupabaseAuthService? _authService;
        private readonly SupabaseFriendService? _friendService;
        private readonly IChatKeyService? _keyService;

        private readonly SemaphoreSlim _reloadGate = new(1, 1);
        private CancellationTokenSource? _pollingCts;
        private Task? _pollingTask;
        private bool _initialLoadCompleted;
        private string? _myPublicKey;

        public ObservableCollection<UIChatBubble> Messages { get; } = new();
        public ObservableCollection<FriendChoice> AvailableFriends { get; } = new();

        private string _messageText = string.Empty;
        public string MessageText
        {
            get => _messageText;
            set
            {
                _messageText = value;
                OnPropertyChanged();
            }
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                _isBusy = value;
                OnPropertyChanged();
                UpdateCanSend();
            }
        }

        private Guid _myUserId = Guid.Empty;
        private Guid _recipientUserId = Guid.Empty;

        private FriendChoice? _selectedFriend;
        public FriendChoice? SelectedFriend
        {
            get => _selectedFriend;
            set
            {
                if (_selectedFriend == value) return;
                _selectedFriend = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedFriendLabel));
                _ = SelectFriendAsync(value?.UserId ?? Guid.Empty);
            }
        }

        private string _selectedFriendPublicKey = string.Empty;

        public string SelectedFriendLabel =>
    SelectedFriend == null
        ? "Keinen Freund ausgewählt"
        : $"Ausgewählt: {SelectedFriend.DisplayText}";

        public ICommand SendCommand { get; }

        public ChatViewModel(
            ChatService chatService,
            SupabaseAuthService? authService = null,
            SupabaseFriendService? friendService = null,
            IChatKeyService? keyService = null)
        {
            _chatService = chatService ?? throw new ArgumentNullException(nameof(chatService));
            _authService = authService;
            _friendService = friendService;
            _keyService = keyService;

            SendCommand = new Command(async () => await SendAsync(), () => CanSend);
            InitializeAsync().ConfigureAwait(false);
        }

        private async Task InitializeAsync()
        {
            try
            {
                if (_authService != null)
                {
                    var idStr = await _authService.GetCurrentUserIdAsync();
                    if (!string.IsNullOrWhiteSpace(idStr) && Guid.TryParse(idStr, out var g))
                    {
                        _myUserId = g;
                    }
                }

                if (_keyService != null)
                {
                    _myPublicKey = await _keyService.GetPublicKeyAsync();
                }
            }
            catch
            {
            }

            await LoadFriendsAsync();
        }

        public async Task RefreshFriendsAsync()
        {
            await LoadFriendsAsync();
        }

        private async Task LoadFriendsAsync()
        {
            if (_myUserId == Guid.Empty || _friendService == null)
                return;

            try
            {
                var friends = (await _friendService.GetFriendsAsync(_myUserId)).ToList();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    AvailableFriends.Clear();

                    foreach (var friend in friends)
                    {
                        var displayName = string.IsNullOrWhiteSpace(friend.DisplayName)
                            ? friend.Username
                            : friend.DisplayName;

                        AvailableFriends.Add(new FriendChoice
                        {
                            UserId = friend.UserId,
                            DisplayText = string.IsNullOrWhiteSpace(displayName)
                                ? "Unbekannter Freund"
                                : displayName,
                            PublicKey = friend.ChatPublicKey ?? string.Empty
                        });
                    }

                    OnPropertyChanged(nameof(SelectedFriendLabel));
                });
            }
            catch
            {
            }
        }

        public async Task LoadConversationAsync(Guid recipientUserId)
        {
            var match = AvailableFriends.FirstOrDefault(x => x.UserId == recipientUserId);
            if (match != null)
            {
                if (!ReferenceEquals(SelectedFriend, match))
                {
                    SelectedFriend = match;
                }
            }
            else
            {
                await SelectFriendAsync(recipientUserId);
                return;
            }

            if (_myUserId != Guid.Empty && _recipientUserId != Guid.Empty)
            {
                await ReloadAsync();
            }
        }

        private async Task SelectFriendAsync(Guid recipientUserId)
        {
            try
            {
                _recipientUserId = recipientUserId;
                _selectedFriendPublicKey = AvailableFriends.FirstOrDefault(x => x.UserId == recipientUserId)?.PublicKey ?? string.Empty;
                OnPropertyChanged(nameof(SelectedFriendLabel));
                UpdateCanSend();

                if (_myUserId != Guid.Empty && _recipientUserId != Guid.Empty)
                {
                    if (!_initialLoadCompleted)
                    {
                        _initialLoadCompleted = true;
                    }

                    await ReloadAsync();
                }
            }
            catch
            {
            }
        }

        public async Task StartPollingAsync()
        {
            try
            {
                if (_myUserId == Guid.Empty || _recipientUserId == Guid.Empty)
                    return;

                if (_pollingTask != null && !_pollingTask.IsCompleted)
                    return;

                _pollingCts = new CancellationTokenSource();
                var token = _pollingCts.Token;

                _pollingTask = Task.Run(async () =>
                {
                    try
                    {
                        using var timer = new PeriodicTimer(PollInterval);

                        while (!token.IsCancellationRequested && await timer.WaitForNextTickAsync(token))
                        {
                            await ReloadAsync();
                        }
                    }
                    catch (OperationCanceledException)
                    {
                    }
                }, token);

                if (!_initialLoadCompleted)
                {
                    _initialLoadCompleted = true;
                    await ReloadAsync();
                }
            }
            catch
            {
            }
        }

        public async Task StopPollingAsync()
        {
            var cts = _pollingCts;
            var pollingTask = _pollingTask;

            _pollingCts = null;
            _pollingTask = null;

            if (cts == null)
                return;

            try
            {
                cts.Cancel();
            }
            catch
            {
            }

            cts.Dispose();

            if (pollingTask != null)
            {
                try
                {
                    await pollingTask;
                }
                catch (OperationCanceledException)
                {
                }
            }
        }

        public Task StopRealtimeAsync() => StopPollingAsync();
        private async Task ReloadAsync()
        {
            try
            {
                if (_myUserId == Guid.Empty || _recipientUserId == Guid.Empty)
                {
                    MainThread.BeginInvokeOnMainThread(() => Messages.Clear());
                    return;
                }

                if (!await _reloadGate.WaitAsync(0))
                    return;

                try
                {
                    var msgs = await _chatService.GetConversationAsync(_myUserId, _recipientUserId, _selectedFriendPublicKey, _myPublicKey);
                    var snapshot = msgs.Select(MapToBubble).ToList();

                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        ApplyConversationSnapshot(snapshot);
                    });
                }
                catch
                {
                }
                finally
                {
                    _reloadGate.Release();
                }
            }
            catch
            {
            }
        }

        private void ApplyConversationSnapshot(IReadOnlyList<UIChatBubble> snapshot)
        {
            if (Messages.Count == 0)
            {
                foreach (var item in snapshot)
                    Messages.Add(item);

                return;
            }

            var commonPrefix = 0;
            while (
                commonPrefix < Messages.Count &&
                commonPrefix < snapshot.Count &&
                Messages[commonPrefix].MessageId == snapshot[commonPrefix].MessageId)
            {
                commonPrefix++;
            }

            if (commonPrefix == Messages.Count && commonPrefix == snapshot.Count)
                return;

            while (Messages.Count > commonPrefix)
                Messages.RemoveAt(Messages.Count - 1);

            for (var i = commonPrefix; i < snapshot.Count; i++)
                Messages.Add(snapshot[i]);
        }

        private UIChatBubble MapToBubble(ChatMessage m)
        {
            return new UIChatBubble
            {
                MessageId = m.Id,
                Text = m.Text,
                SentAt = m.SentAt.ToLocalTime(),
                IsMine = m.SenderId == _myUserId,
                SenderId = m.SenderId
            };
        }

        private bool CanSend =>
            !IsBusy &&
            !string.IsNullOrWhiteSpace(MessageText) &&
            _myUserId != Guid.Empty &&
            _recipientUserId != Guid.Empty;

        private void UpdateCanSend()
        {
            if (SendCommand is Command c)
                c.ChangeCanExecute();

            OnPropertyChanged(nameof(CanSend));
        }

        private async Task SendAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(MessageText) || _recipientUserId == Guid.Empty)
                    return;

                var text = MessageText.Trim();
                MessageText = string.Empty;

                var msg = new ChatMessage
                {
                    SenderId = _myUserId,
                    RecipientUserId = _recipientUserId,
                    Text = text,
                    SentAt = DateTime.UtcNow
                };

                IsBusy = true;
                try
                {
                    if (string.IsNullOrWhiteSpace(_selectedFriendPublicKey))
                    {
                        throw new InvalidOperationException("Kein öffentlicher Schlüssel für den ausgewählten Freund vorhanden.");
                    }

                    var created = await _chatService.SendMessageAsync(msg, _selectedFriendPublicKey);

                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        if (!Messages.Any(x => x.MessageId == created.Id))
                        {
                            Messages.Add(MapToBubble(created));
                        }
                    });
                }
                catch (Exception ex)
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                        Application.Current?.MainPage?.DisplayAlert("Fehler", $"Nachricht konnte nicht gesendet werden: {ex.Message}", "OK")
                    );
                }
                finally
                {
                    IsBusy = false;
                }
            }
            catch
            {
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    public class FriendChoice
    {
        public Guid UserId { get; set; }
        public string DisplayText { get; set; } = string.Empty;
        public string PublicKey { get; set; } = string.Empty;
    }

    public class UIChatBubble
    {
        public Guid MessageId { get; set; }
        public string Text { get; set; } = string.Empty;
        public bool IsMine { get; set; }
        public DateTime SentAt { get; set; }
        public Guid SenderId { get; set; }
    }
}