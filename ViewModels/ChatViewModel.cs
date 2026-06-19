using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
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

        public ObservableCollection<UIChatBubble> Messages { get; } = new ObservableCollection<UIChatBubble>();

        private string _messageText;
        public string MessageText
        {
            get => _messageText;
            set { _messageText = value; OnPropertyChanged(); UpdateCanSend(); }
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set { _isBusy = value; OnPropertyChanged(); UpdateCanSend(); }
        }

        public ICommand SendCommand { get; }

        private Guid _myUserId = Guid.Empty;

        public ChatViewModel(ChatService chatService, SupabaseAuthService? authService = null)
        {
            _chatService = chatService ?? throw new ArgumentNullException(nameof(chatService));
            _authService = authService;

            SendCommand = new Command(async () => await SendAsync(), () => CanSend);

            // subscribe to incoming messages (in-app)
            _chatService.MessageReceived += (s, m) =>
            {
                var bubble = MapToBubble(m);
                MainThread.BeginInvokeOnMainThread(() => Messages.Add(bubble));
            };

            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            // try determine own user id
            try
            {
                if (_authService != null)
                {
                    var idStr = await _authService.GetCurrentUserIdAsync();
                    if (!string.IsNullOrEmpty(idStr) && Guid.TryParse(idStr, out var g)) _myUserId = g;
                }
            }
            catch { }

            // load history
            try
            {
                var msgs = await _chatService.GetAllAsync();
                foreach (var m in msgs)
                {
                    Messages.Add(MapToBubble(m));
                }
            }
            catch { }
        }

        private UIChatBubble MapToBubble(ChatMessage m)
        {
            return new UIChatBubble
            {
                Text = m.Text,
                SentAt = m.SentAt.ToLocalTime(),
                IsMine = m.SenderId == _myUserId,
                SenderId = m.SenderId
            };
        }

        private bool CanSend => !IsBusy && !string.IsNullOrWhiteSpace(MessageText);

        private void UpdateCanSend()
        {
            if (SendCommand is Command c) c.ChangeCanExecute();
            OnPropertyChanged(nameof(CanSend));
        }

        private async Task SendAsync()
        {
            if (string.IsNullOrWhiteSpace(MessageText)) return;

            var text = MessageText.Trim();
            MessageText = string.Empty;

            // optimistic UI add
            var outgoing = new UIChatBubble { Text = text, IsMine = true, SentAt = DateTime.Now, SenderId = _myUserId };
            Messages.Add(outgoing);

            // build ChatMessage
            var msg = new ChatMessage
            {
                SenderId = _myUserId == Guid.Empty ? Guid.NewGuid() : _myUserId,
                Text = text,
                SentAt = DateTime.UtcNow
            };

            IsBusy = true;
            try
            {
                await _chatService.SendMessageAsync(msg);
            }
            finally
            {
                IsBusy = false;
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    public class UIChatBubble
    {
        public string Text { get; set; }
        public bool IsMine { get; set; }
        public DateTime SentAt { get; set; }
        public Guid SenderId { get; set; }
    }
}
