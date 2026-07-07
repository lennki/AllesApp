using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using AllesApp.Models;
using AllesApp.Services.Calendar;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.ApplicationModel;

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

        [ObservableProperty]
        private bool _isEditEventFormVisible;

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

        private Guid _editEventId;
        public Guid EditEventId
        {
            get => _editEventId;
            set => SetProperty(ref _editEventId, value);
        }

        private string _editEventTitle = string.Empty;
        public string EditEventTitle
        {
            get => _editEventTitle;
            set => SetProperty(ref _editEventTitle, value);
        }

        private string? _editEventDescription;
        public string? EditEventDescription
        {
            get => _editEventDescription;
            set => SetProperty(ref _editEventDescription, value);
        }

        private string? _editEventLocation;
        public string? EditEventLocation
        {
            get => _editEventLocation;
            set => SetProperty(ref _editEventLocation, value);
        }

        private DateTime _editEventStartDate = DateTime.Today;
        public DateTime EditEventStartDate
        {
            get => _editEventStartDate;
            set
            {
                if (SetProperty(ref _editEventStartDate, value))
                {
                    if (EditEventEndDate < value)
                    {
                        EditEventEndDate = value;
                    }
                }
            }
        }

        private TimeSpan _editEventStartTime = new(9, 0, 0);
        public TimeSpan EditEventStartTime
        {
            get => _editEventStartTime;
            set => SetProperty(ref _editEventStartTime, value);
        }

        private DateTime _editEventEndDate = DateTime.Today;
        public DateTime EditEventEndDate
        {
            get => _editEventEndDate;
            set => SetProperty(ref _editEventEndDate, value);
        }

        private TimeSpan _editEventEndTime = new(10, 0, 0);
        public TimeSpan EditEventEndTime
        {
            get => _editEventEndTime;
            set => SetProperty(ref _editEventEndTime, value);
        }

        private bool _editEventAllDay;
        public bool EditEventAllDay
        {
            get => _editEventAllDay;
            set => SetProperty(ref _editEventAllDay, value);
        }

        public KalenderViewModel(CalendarService calendarService)
        {
            _calendarService = calendarService;
            ResetNewEventDefaults(SelectedDate);

            // Subscribe auf EventCreated, um UI automatisch zu aktualisieren
            //_calendarService.EventCreated += CalendarService_EventCreated;

            _ = LoadEventsForSelectedDateAsync();
        }

        private void CalendarService_EventCreated(object? sender, CalendarEvent e)
        {
            // Nur neu laden / anzeigen, wenn der neue Eintrag in den aktuell sichtbaren Tag fällt.
            if (e.StartDate.Date <= SelectedDate.Date && e.EndDate.Date >= SelectedDate.Date)
            {
                // Auf UI-Thread neu laden (sicher)
                MainThread.BeginInvokeOnMainThread(async () => await LoadEventsForSelectedDateAsync());
            }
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

        private void ResetEditEventForm()
        {
            EditEventId = Guid.Empty;
            EditEventTitle = string.Empty;
            EditEventDescription = null;
            EditEventLocation = null;
            EditEventStartDate = SelectedDate.Date;
            EditEventEndDate = SelectedDate.Date;
            EditEventStartTime = new TimeSpan(9, 0, 0);
            EditEventEndTime = new TimeSpan(10, 0, 0);
            EditEventAllDay = false;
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
        private void OpenEditEvent(CalendarEvent eventData)
        {
            EditEventId = eventData.Id;
            EditEventTitle = eventData.Title;
            EditEventDescription = eventData.Description;
            EditEventLocation = eventData.Location;
            EditEventAllDay = eventData.AllDay;

            EditEventStartDate = eventData.StartDate.Date;
            EditEventEndDate = eventData.EndDate.Date;

            if (!EditEventAllDay)
            {
                EditEventStartTime = eventData.StartDate.TimeOfDay;
                EditEventEndTime = eventData.EndDate.TimeOfDay;
            }

            IsEditEventFormVisible = true;
            SelectedEvent = eventData;
        }

        [RelayCommand]
        private void CancelEditEvent()
        {
            IsEditEventFormVisible = false;
            SelectedEvent = null;
            ResetEditEventForm();
        }

        [RelayCommand]
        private async Task SaveEditEventAsync()
        {
            try
            {
                ErrorMessage = null;

                if (EditEventId == Guid.Empty)
                {
                    ErrorMessage = "Kein Eintrag zum Bearbeiten ausgewählt.";
                    return;
                }

                if (string.IsNullOrWhiteSpace(EditEventTitle))
                {
                    ErrorMessage = "Bitte einen Titel eingeben.";
                    return;
                }

                var start = EditEventAllDay
                    ? EditEventStartDate.Date
                    : EditEventStartDate.Date.Add(EditEventStartTime);

                var end = EditEventAllDay
                    ? EditEventEndDate.Date
                    : EditEventEndDate.Date.Add(EditEventEndTime);

                if (EditEventAllDay)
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
                    Id = EditEventId,
                    Title = EditEventTitle.Trim(),
                    Description = EditEventDescription,
                    Location = EditEventLocation,
                    StartDate = start,
                    EndDate = end,
                    AllDay = EditEventAllDay
                };

                await _calendarService.UpdateEventAsync(eventData);

                IsEditEventFormVisible = false;
                ResetEditEventForm();
                await LoadEventsForSelectedDateAsync();
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
            }
        }

        [RelayCommand]
        private async Task DeleteSelectedEditEventAsync()
        {
            if (EditEventId == Guid.Empty)
                return;

            try
            {
                ErrorMessage = null;

                await _calendarService.DeleteEventAsync(EditEventId.ToString());

                IsEditEventFormVisible = false;
                ResetEditEventForm();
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