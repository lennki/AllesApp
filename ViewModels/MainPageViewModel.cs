using AllesApp.Models;
using AllesApp.Services;
using AllesApp.Services.Calendar;
using AllesApp.Services.Chat;
using AllesApp.Services.Supabase;
using AllesApp.Services.ToDo;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;



namespace AllesApp.ViewModels
{
    public partial class MainPageViewModel : ObservableObject
    {
        private readonly CalendarService _calendarService;
        private readonly ToDoService _toDoService;
        private readonly ChatService _chatService;
        private readonly SupabaseAuthService _authService;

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
            var nextEvent = await _calendarService.GetNextEventAsync();
            if (nextEvent == null) { return; }

            NextCalendarEventDate = nextEvent.StartDate.ToString("dd.MM.yyyy");
            NextCalendarEventTime = nextEvent.StartDate.ToString("HH:mm");
            NextCalendarEventTitle = nextEvent.Title;
        }
        public async Task LoadTodaysTasksAsync()
        {
            var tasks = await _toDoService.GetUnfinishedTasksByDayAsync(DateTime.Today);

            TodaysTasks.Clear();

            foreach(var task in tasks.Take(4))
            {
                TodaysTasks.Add(task);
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

            var messages =
                await _chatService.GetUnreadMessagesAsync(userId);

            ChatMessages.Clear();
            foreach (var message in messages.Take(3))
            {
                ChatMessages.Add(message);
            }
        }
    }
}
