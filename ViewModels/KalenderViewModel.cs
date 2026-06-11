using System;
using System.Collections.ObjectModel;
using System.Linq;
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

        [ObservableProperty]
        private bool _isNewEventFormVisible;

        private string _newEventTitle = string.Empty;
        public string NewEventTitle
        {
            get => _newEventTitle;
            set => SetProperty(ref _newEventTitle, value);
        }

        private string? _newEventDescription;
        public string? NewEventDescription
        {
            get => _newEventDescription;
            set => SetProperty(ref _newEventDescription, value);
        }

        private string? _newEventLocation;
        public string? NewEventLocation
        {
            get => _newEventLocation;
            set => SetProperty(ref _newEventLocation, value);
        }

        private DateTime _newEventStartDate = DateTime.Today;
        public DateTime NewEventStartDate
        {
            get => _newEventStartDate;
            set
            {
                if (SetProperty(ref _newEventStartDate, value))
                {
                    if (NewEventEndDate < value)
                    {
                        NewEventEndDate = value;
                    }
                }
            }
        }
        

        private TimeSpan _newEventStartTime = new(9, 0, 0);
        public TimeSpan NewEventStartTime
        {
            get => _newEventStartTime;
            set => SetProperty(ref _newEventStartTime, value);
        }

        private DateTime _newEventEndDate = DateTime.Today;
        public DateTime NewEventEndDate
        {
            get => _newEventEndDate;
            set => SetProperty(ref _newEventEndDate, value);
        }

        private TimeSpan _newEventEndTime = new(10, 0, 0);
        public TimeSpan NewEventEndTime
        {
            get => _newEventEndTime;
            set => SetProperty(ref _newEventEndTime, value);
        }

        private bool _newEventAllDay;
        public bool NewEventAllDay
        {
            get => _newEventAllDay;
            set => SetProperty(ref _newEventAllDay, value);
        }

        public KalenderViewModel(CalendarService calendarService)
        {
            _calendarService = calendarService;
            ResetNewEventDefaults(SelectedDate);
            _ = LoadEventsForSelectedDateAsync();
        }

        partial void OnSelectedDateChanged(DateTime value)
        {
            ResetNewEventDefaults(value);
            _ = LoadEventsForSelectedDateAsync();
        }

        private void ResetNewEventDefaults(DateTime date)
        {
            NewEventStartDate = date.Date;
            NewEventEndDate = date.Date;
            NewEventStartTime = new TimeSpan(9, 0, 0);
            NewEventEndTime = new TimeSpan(10, 0, 0);
            NewEventAllDay = false;
        }

        private void ResetNewEventForm()
        {
            NewEventTitle = string.Empty;
            NewEventDescription = null;
            NewEventLocation = null;
            ResetNewEventDefaults(SelectedDate);
        }

        [RelayCommand]
        private async Task GoToTodayAsync()
        {
            SelectedDate = DateTime.Today;
            ResetNewEventDefaults(SelectedDate);
            await LoadEventsForSelectedDateAsync();
        }

        [RelayCommand]
        private void ToggleNewEventForm()
        {
            IsNewEventFormVisible = !IsNewEventFormVisible;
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
        private async Task CreateNewEventAsync()
        {
            try
            {
                ErrorMessage = null;

                if (string.IsNullOrWhiteSpace(NewEventTitle))
                {
                    ErrorMessage = "Bitte einen Titel eingeben.";
                    return;
                }

                var start = NewEventAllDay
                    ? NewEventStartDate.Date
                    : NewEventStartDate.Date.Add(NewEventStartTime);

                var end = NewEventAllDay
                    ? NewEventEndDate.Date
                    : NewEventEndDate.Date.Add(NewEventEndTime);

                if (NewEventAllDay)
                {
                    if (end.Date < start.Date)
                    {
                        ErrorMessage = "Das Enddatum muss nach dem Startdatum liegen.";
                        return;
                    }
                }
                else
                {
                    if (end <= start)
                    {
                        ErrorMessage = "Das Enddatum muss nach dem Startdatum liegen.";
                        return;
                    }
                }

                var eventData = new CalendarEvent
                {
                    Title = NewEventTitle.Trim(),
                    Description = NewEventDescription,
                    Location = NewEventLocation,
                    StartDate = start,
                    EndDate = end,
                    AllDay = NewEventAllDay
                };

                await _calendarService.CreateEventAsync(eventData);

                ResetNewEventForm();
                IsNewEventFormVisible = false;
                await LoadEventsForSelectedDateAsync();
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