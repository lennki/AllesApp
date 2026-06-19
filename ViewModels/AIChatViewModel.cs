using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel;
using AllesApp.Models;

namespace AllesApp.ViewModels
{
    public class AIChatViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<ChatBubble> Messages { get; } = new ObservableCollection<ChatBubble>();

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

        private readonly Services.AI.IAIService _aiService;
        private readonly Services.Tools.IToolRunner _toolRunner;

        // parameterless ctor kept for design-time; if DI is available prefer the other ctor
        public AIChatViewModel() : this(null, null)
        {
        }

        public AIChatViewModel(Services.AI.IAIService aiService, Services.Tools.IToolRunner toolRunner)
        {
            _aiService = aiService;
            _toolRunner = toolRunner;

            // sample starting messages
            Messages.Add(new ChatBubble { Text = "Willkommen im KI-Chat! Frag mich etwas.", IsMine = false, SentAt = DateTime.Now });

            SendCommand = new Command(async () => await SendAsync(), () => CanSend);
        }

        private bool CanSend => !IsBusy && !string.IsNullOrWhiteSpace(MessageText);

        private void UpdateCanSend()
        {
            if (SendCommand is Command c)
            {
                c.ChangeCanExecute();
            }
            OnPropertyChanged(nameof(CanSend));
        }

        private async Task SendAsync()
        {
            if (string.IsNullOrWhiteSpace(MessageText)) return;

            var text = MessageText.Trim();
            MessageText = string.Empty;

            // add user message
            var userMsg = new ChatBubble { Text = text, IsMine = true, SentAt = DateTime.Now };
            Messages.Add(userMsg);

            // call AI service
            IsBusy = true;
            try
            {
                if (_aiService == null)
                {
                    // fallback simulated reply
                    await Task.Delay(500);
                    var reply = new ChatBubble { Text = "(Simulierter KI-Antwort) Ich habe deine Nachricht erhalten: '" + text + "'", IsMine = false, SentAt = DateTime.Now };
                    MainThread.BeginInvokeOnMainThread(() => Messages.Add(reply));
                    return;
                }

                var req = new Services.AI.Models.AiRequest { Prompt = text };
                var aiResp = await _aiService.GetResponseAsync(req);

                if (aiResp?.ToolCall != null && _toolRunner != null)
                {
                    // execute requested tool and append its output
                    var toolReq = new Services.Tools.ToolCallRequest { Tool = aiResp.ToolCall.Tool, Input = aiResp.ToolCall.Input };
                    var toolRes = await _toolRunner.ExecuteAsync(toolReq);

                    var replyText = aiResp.Text ?? string.Empty;
                    if (toolRes != null)
                    {
                        replyText += "\n\n[Tool Output] " + toolRes.Output;
                    }

                    var reply = new ChatBubble { Text = replyText, IsMine = false, SentAt = DateTime.Now };
                    MainThread.BeginInvokeOnMainThread(() => Messages.Add(reply));
                }
                else
                {
                    var reply = new ChatBubble { Text = aiResp?.Text ?? "(leere Antwort)", IsMine = false, SentAt = DateTime.Now };
                    MainThread.BeginInvokeOnMainThread(() => Messages.Add(reply));
                }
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

    public class ChatBubble
    {
        public string Text { get; set; }
        public bool IsMine { get; set; }
        public DateTime SentAt { get; set; }
        public string SenderName { get; set; }
    }
}
