using AllesApp.Models;
using AllesApp.Services;
using AllesApp.Services.Calendar;
using AllesApp.Services.Chat;
using AllesApp.Services.Supabase;
using AllesApp.Services.ToDo;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AllesApp.ViewModels
{
    public partial class MainPageViewModel : ObservableObject
    {
        private readonly CalendarService _calendarService;
        private readonly ToDoService _toDoService;
        private readonly ChatService _chatService;
        private readonly SupabaseAuthService _authService;

        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
        private CancellationTokenSource? _pollingCts;
        private Task? _pollingTask;

        // verhindert gleichzeitiges Laden der Chat-Vorschau
        private readonly SemaphoreSlim _chatReloadGate = new(1, 1);

        [ObservableProperty]
        private string nextCalendarEventDate = "";

        [ObservableProperty]
        private string? nextCalendarEventTime = "";

        [ObservableProperty]
        private string nextCalendarEventTitle = "Keine weiteren Termine.";

        [ObservableProperty]
        private ObservableCollection<TaskItem> todaysTasks = new();
        
        [ObservableProperty]
        private ObservableCollection<ChatMessage> chatMessages = new();


        public MainPageViewModel(CalendarService calendarService, ToDoService toDoService, ChatService chatService, SupabaseAuthService authService)
        {
            _calendarService = calendarService;
            _toDoService = toDoService;
            _chatService = chatService;
            _authService = authService;
        }

        public async Task LoadNextCalendarEventAsync()
        {
            try
            {
                var userIdStr = await _authService.GetCurrentUserIdAsync();
                if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
                {
                    NextCalendarEventTitle = "Keine weiteren Termine.";
                    NextCalendarEventDate = "";
                    NextCalendarEventTime = null;
                    return;
                }

                var now = DateTime.Now;
                // alle expandierten Events holen und nach Owner filtern
                var allEvents = await _calendarService.GetExpandedEventsInRangeAsync(now, now.AddYears(1));
                var mine = allEvents
                    .Where(e => e.OwnerId.HasValue && e.OwnerId.Value == userId)
                    .Where(e => e.StartDate >= now)
                    .OrderBy(e => e.StartDate)
                    .FirstOrDefault();

                if (mine == null)
                {
                    NextCalendarEventTitle = "Keine weiteren Termine.";
                    NextCalendarEventDate = "";
                    NextCalendarEventTime = null;
                    return;
                }

                NextCalendarEventDate = mine.StartDate.ToString("dd.MM.yyyy");
                NextCalendarEventTime = mine.StartDate.ToString("HH:mm");
                NextCalendarEventTitle = mine.Title;
            }
            catch
            {
                NextCalendarEventTitle = "Keine weiteren Termine.";
                NextCalendarEventDate = "";
                NextCalendarEventTime = null;
            }
        }

        public async Task LoadTodaysTasksAsync()
        {
            try
            {
                var userIdStr = await _authService.GetCurrentUserIdAsync();
                if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
                {
                    TodaysTasks.Clear();
                    return;
                }

                var tasks = await _toDoService.GetUnfinishedTasksByDayAsync(DateTime.Today);
                var mine = tasks.Where(t => t.UserId.HasValue && t.UserId.Value == userId).ToList();

                TodaysTasks.Clear();

                foreach(var task in mine.Take(4))
                {
                    TodaysTasks.Add(task);
                }
            }
            catch
            {
                TodaysTasks.Clear();
            }
        }

        public async Task UpdateTaskStatusAsync(TaskItem task)
        {
            await _toDoService.UpdateTaskAsync(task);

            TodaysTasks.Remove(task);
            await LoadTodaysTasksAsync();
        }

        public async Task LoadUnreadChatMessagesAsync()
        {
            var userIdStr = await _authService.GetCurrentUserIdAsync();

            if (string.IsNullOrEmpty(userIdStr))
                return;

            if (!Guid.TryParse(userIdStr, out var userId))
                return;

            // Verhindere parallele Loads
            if (!await _chatReloadGate.WaitAsync(0))
                return;

            try
            {
                var messages = (await _chatService.GetUnreadMessagesAsync(userId))
                    .OrderByDescending(m => m.SentAt)
                    .Take(3)
                    .ToList();

                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    var snapshotIds = new HashSet<Guid>(messages.Select(m => m.Id));

                    for (int i = ChatMessages.Count - 1; i >= 0; i--)
                    {
                        if (!snapshotIds.Contains(ChatMessages[i].Id))
                            ChatMessages.RemoveAt(i);
                    }

                    for (int i = 0; i < messages.Count; i++)
                    {
                        var msg = messages[i];
                        var existing = ChatMessages.FirstOrDefault(x => x.Id == msg.Id);
                        if (existing == null)
                        {
                            // falls Index größer als aktuelle Länge, füge ans Ende an
                            if (i >= ChatMessages.Count)
                                ChatMessages.Add(msg);
                            else
                                ChatMessages.Insert(i, msg);
                        }
                        else
                        {
                            var currentIndex = ChatMessages.IndexOf(existing);
                            ChatMessages[currentIndex] = msg;

                            if (currentIndex != i)
                            {
                                ChatMessages.Move(currentIndex, i);
                            }
                        }
                    }
                });
            }
            catch
            {
            }
            finally
            {
                _chatReloadGate.Release();
            }
        }

        public async Task StartPollingAsync()
        {
            // wenn bereits läuft, nichts tun
            if (_pollingTask != null && !_pollingTask.IsCompleted) return;

            _pollingCts = new CancellationTokenSource();
            var token = _pollingCts.Token;

            // sofort einmal laden bevor der Timer startet
            try
            {
                await LoadUnreadChatMessagesAsync();
            }
            catch
            {
            }

            _pollingTask = Task.Run(async () =>
            {
                try
                {
                    using var timer = new PeriodicTimer(PollInterval);
                    while (!token.IsCancellationRequested && await timer.WaitForNextTickAsync(token))
                    {
                        try
                        {
                            await LoadUnreadChatMessagesAsync();
                        }
                        catch
                        {
                            // Fehler schlucken — Polling soll weiterlaufen
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                }
            }, token);
        }

        public async Task StopPollingAsync()
        {
            var cts = _pollingCts;
            var task = _pollingTask;

            _pollingCts = null;
            _pollingTask = null;

            if (cts == null) return;

            try { cts.Cancel(); } catch { }
            cts.Dispose();

            if (task != null)
            {
                try { await task; } catch (OperationCanceledException) { }
            }
        }
    }
}
