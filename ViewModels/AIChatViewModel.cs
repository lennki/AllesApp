using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Microsoft.Maui.ApplicationModel;
using System.Text.Json;
using System.Text;
using System.Linq;
using AllesApp.Models;
using System.Diagnostics;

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
            Debug.WriteLine(aiService.GetType().FullName);
            Debug.WriteLine(toolRunner.GetType().FullName);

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

        public async Task AddCalendarEvent()
        {
            var json = File.ReadAllText("CalendarEvent");
            using var doc = JsonDocument.Parse(json);
        }

        private async Task SendAsync()
        {
            if (string.IsNullOrWhiteSpace(MessageText)) return;

            var text = MessageText.Trim();
            MessageText = string.Empty;

            // Build a prompt that includes the current user input and the last 6 previous messages
            var previousMessages = new List<ChatBubble>();
            var startIndex = Math.Max(0, Messages.Count - 6);
            for (int i = startIndex; i < Messages.Count; i++)
            {
                previousMessages.Add(Messages[i]);
            }

            string systemPrompt = $"Du bist ein KI-Assitent in der 'Alles App', zur Verwaltung von Kalendereinträgen, To-Do - Listen, Maps und Chats mit Freunden. " +
                $"Antworte primär zu diesen Funktionen und verweise ggf. auf die App-Funktionen, wenn eine Frage außerhalb dieser Bereiche liegt.\n" +
                $"Berücksichtige dabei den bisherigen Chatverlauf.\n" +
                $"Wichtig: Bei To-Do-Listen reicht der Listenname. Frage niemals nach einer Listen-ID.\n" +
                $"Wenn der Nutzer z. B. 'Uni' nennt, suche oder verwende die Liste anhand des Namens.\n" +
                $"Nur wenn mehrere Listen denselben Namen haben, frage nach einer genaueren Bezeichnung.";

            var sb = new StringBuilder();

            sb.Append(systemPrompt);
            sb.AppendLine();

            sb.AppendLine("Chatverlauf:");
            foreach (var m in previousMessages)
            {
                var sender = m.IsMine ? "User" : "KI";
                sb.AppendLine($"{sender}: {m.Text}");
            }
            sb.AppendLine();

            sb.AppendLine("Aktuelle Nutzereingabe:");
            sb.AppendLine(text);

            // add user message to UI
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

                var req = new Services.AI.Models.AiRequest { Prompt = sb.ToString() };
                var aiResp = await _aiService.GetResponseAsync(req);

                if (aiResp?.ToolCall != null && _toolRunner != null)
                {
                    // execute requested tool and append its output
                    var toolReq = new Services.Tools.ToolCallRequest 
                    { 
                        Tool = aiResp.ToolCall.Tool,
                        Input = aiResp.ToolCall.Input 
                    };
                    var toolRes = await _toolRunner.ExecuteAsync(toolReq);

                    var replyText = ExtractReplyText(aiResp.Text);
                    if (toolRes != null)
                    {
                        replyText += "\n\n[Tool Output] " + toolRes.Output;
                    }

                    var reply = new ChatBubble { Text = replyText, IsMine = false, SentAt = DateTime.Now };
                    MainThread.BeginInvokeOnMainThread(() => Messages.Add(reply));
                }
                else
                {
                    var reply = new ChatBubble { Text = ExtractReplyText(aiResp?.Text) ?? "(leere Antwort)", IsMine = false, SentAt = DateTime.Now };
                    MainThread.BeginInvokeOnMainThread(() => Messages.Add(reply));
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        private string ExtractReplyText(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;

            // If it looks like JSON try to extract textual parts
            var s = raw.Trim();
            if (s.StartsWith("{") || s.StartsWith("["))
            {
                try
                {
                    using var doc = JsonDocument.Parse(s);
                    var sb = new StringBuilder();
                    CollectText(doc.RootElement, sb, 0);
                    var result = sb.ToString().Trim();
                    if (!string.IsNullOrEmpty(result)) return result;
                }
                catch { }
            }

            // fallback: return raw as-is (trimmed)
            return raw.Trim();
        }

        private void CollectText(JsonElement el, StringBuilder sb, int depth)
        {
            if (depth > 10) return; // avoid too deep recursion

            switch (el.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var prop in el.EnumerateObject())
                    {
                        var name = prop.Name?.ToLowerInvariant() ?? string.Empty;
                        if (name == "text" || name == "output" || name == "content" || name == "message")
                        {
                            if (prop.Value.ValueKind == JsonValueKind.String)
                            {
                                if (sb.Length > 0) sb.Append(" ");
                                sb.Append(prop.Value.GetString());
                            }
                            else
                            {
                                CollectText(prop.Value, sb, depth + 1);
                            }
                        }
                        else
                        {
                            CollectText(prop.Value, sb, depth + 1);
                        }
                    }
                    break;
                case JsonValueKind.Array:
                    foreach (var it in el.EnumerateArray()) CollectText(it, sb, depth + 1);
                    break;
                case JsonValueKind.String:
                    if (sb.Length > 0) sb.Append(" ");
                    sb.Append(el.GetString());
                    break;
                default:
                    break;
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
