using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using AllesApp.Models;
using AllesApp.Services.Chat;
using AllesApp.Services.Supabase;

namespace AllesApp.ViewModels
{
    public class ChatViewModel : INotifyPropertyChanged
    {
        private readonly ChatService _chatService;
        private readonly SupabaseAuthService? _authService;
        private readonly SupabaseFriendService? _friendService;
        private readonly SupabaseRealtimeChatService? _realtimeService;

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
                UpdateCanSend();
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

        public string SelectedFriendLabel =>
            SelectedFriend == null
                ? "Kein Freund ausgewählt"
                : $"Ausgewählt: {SelectedFriend.DisplayText}";

        public ICommand SendCommand { get; }

        public ChatViewModel(
            ChatService chatService,
            SupabaseAuthService? authService = null,
            SupabaseFriendService? friendService = null,
            SupabaseRealtimeChatService? realtimeService = null)
        {
            _chatService = chatService ?? throw new ArgumentNullException(nameof(chatService));
            _authService = authService;
            _friendService = friendService;
            _realtimeService = realtimeService;

            if (_realtimeService != null)
            {
                _realtimeService.MessageReceived += (_, msg) =>
                {
                    if (msg == null) return;

                    var isCurrentConversation =
                        (_myUserId != Guid.Empty && _recipientUserId != Guid.Empty) &&
                        (
                            (msg.SenderId == _myUserId && msg.RecipientUserId == _recipientUserId) ||
                            (msg.SenderId == _recipientUserId && msg.RecipientUserId == _myUserId)
                        );

                    if (!isCurrentConversation)
                        return;

                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        if (!Messages.Any(x => x.MessageId == msg.Id))
                        {
                            Messages.Add(MapToBubble(msg));
                        }
                    });
                };
            }

            SendCommand = new Command(async () => await SendAsync(), () => CanSend);
            _ = InitializeAsync();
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
                            DisplayText = $"{displayName} ({friend.UserId})"
                        });
                    }

                    if (SelectedFriend == null && AvailableFriends.Count > 0)
                    {
                        SelectedFriend = AvailableFriends[0];
                    }

                    OnPropertyChanged(nameof(SelectedFriendLabel));
                });
            }
            catch
            {
            }
        }

        public Task LoadConversationAsync(Guid recipientUserId)
        {
            var match = AvailableFriends.FirstOrDefault(x => x.UserId == recipientUserId);
            if (match != null)
            {
                SelectedFriend = match;
            }
            else
            {
                _ = SelectFriendAsync(recipientUserId);
            }

            return Task.CompletedTask;
        }

        private async Task SelectFriendAsync(Guid recipientUserId)
        {
            _recipientUserId = recipientUserId;
            OnPropertyChanged(nameof(SelectedFriendLabel));
            UpdateCanSend();

            if (_realtimeService != null && _myUserId != Guid.Empty && _recipientUserId != Guid.Empty)
            {
                await _realtimeService.SubscribeAsync(_myUserId, _recipientUserId);
            }

            await ReloadAsync();
        }

        public async Task StopRealtimeAsync()
        {
            if (_realtimeService != null)
            {
                await _realtimeService.UnsubscribeAsync();
            }
        }

        private async Task ReloadAsync()
        {
            if (_myUserId == Guid.Empty || _recipientUserId == Guid.Empty)
            {
                MainThread.BeginInvokeOnMainThread(() => Messages.Clear());
                return;
            }

            try
            {
                var msgs = await _chatService.GetConversationAsync(_myUserId, _recipientUserId);

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    Messages.Clear();
                    foreach (var m in msgs)
                    {
                        Messages.Add(MapToBubble(m));
                    }
                });
            }
            catch
            {
            }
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
                var created = await _chatService.SendMessageAsync(msg);

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (!Messages.Any(x => x.MessageId == created.Id))
                    {
                        Messages.Add(MapToBubble(created));
                    }
                });
            }
            finally
            {
                IsBusy = false;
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