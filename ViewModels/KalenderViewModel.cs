using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AllesApp.Models;
using AllesApp.Services.Calendar;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AllesApp.ViewModels
{
    public partial class KalenderViewModel : ObservableObject
    {
        private readonly CalendarService _calendarService;

        [ObservableProperty]
        private ObservableCollection<CalendarEvent> _events = new();

        [ObservableProperty]
        private CalendarEvent? _selectedEvent;

        [ObservableProperty]
        private DateTime _selectedDate = DateTime.Today;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private string? _errorMessage;

        public KalenderViewModel(CalendarService calendarService)
        {
            _calendarService = calendarService;
            _ = LoadEventsForSelectedDateAsync();
        }

        [RelayCommand]
        private async Task LoadEventsForSelectedDateAsync()
        {
            try
            {
                IsLoading = true;
                ErrorMessage = null;

                var items = await _calendarService.GetEventsByDayAsync(SelectedDate);
                Events = new ObservableCollection<CalendarEvent>(
                    items.OrderBy(e => e.StartDate));
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private async Task LoadExpandedRangeAsync()
        {
            try
            {
                IsLoading = true;
                ErrorMessage = null;

                var start = SelectedDate.Date;
                var end = start.AddDays(7).AddTicks(-1);

                var items = await _calendarService.GetExpandedEventsInRangeAsync(start, end);
                Events = new ObservableCollection<CalendarEvent>(items);
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private async Task CreateEventAsync(CalendarEvent eventData)
        {
            try
            {
                ErrorMessage = null;

                var created = await _calendarService.CreateEventAsync(eventData);
                Events.Add(created);
                Events = new ObservableCollection<CalendarEvent>(
                    Events.OrderBy(e => e.StartDate));
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
        }

        [RelayCommand]
        private async Task UpdateEventAsync(CalendarEvent eventData)
        {
            try
            {
                ErrorMessage = null;

                var updated = await _calendarService.UpdateEventAsync(eventData);
                var existing = Events.FirstOrDefault(e => e.Id == updated.Id);

                if (existing != null)
                {
                    var index = Events.IndexOf(existing);
                    Events[index] = updated;
                }

                Events = new ObservableCollection<CalendarEvent>(
                    Events.OrderBy(e => e.StartDate));
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
        }

        [RelayCommand]
        private async Task DeleteEventAsync(CalendarEvent? eventData)
        {
            if (eventData == null)
                return;

            try
            {
                ErrorMessage = null;

                await _calendarService.DeleteEventAsync(eventData.Id.ToString());
                Events.Remove(eventData);

                if (SelectedEvent?.Id == eventData.Id)
                {
                    SelectedEvent = null;
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
        }

        [RelayCommand]
        private void SelectEvent(CalendarEvent? eventData)
        {
            SelectedEvent = eventData;
        }

        [RelayCommand]
        private async Task ChangeDateAsync(string offsetDaysStr)
        {
            if (int.TryParse(offsetDaysStr, out int offsetDays))
            {
                SelectedDate = SelectedDate.AddDays(offsetDays);
                await LoadEventsForSelectedDateAsync();
            }
        }
    }
}