using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AllesApp.Models;

namespace AllesApp.Services.Calendar
{
    public class CalendarService
    {
        private readonly List<CalendarEvent> _events = new();

        // Get events for a specific date range
        public async Task<List<CalendarEvent>> GetEventsInRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await Task.FromResult(
                _events
                    .Where(e => e.StartDate.Date <= endDate.Date && e.EndDate.Date >= startDate.Date)
                    .ToList()
            );
        }

        // Get events for a specific day
        public async Task<List<CalendarEvent>> GetEventsByDayAsync(DateTime date)
        {
            var startOfDay = date.Date;
            var endOfDay = startOfDay.AddDays(1).AddTicks(-1);
            return await GetEventsInRangeAsync(startOfDay, endOfDay);
        }

        // Get expanded recurring events
        public async Task<List<CalendarEvent>> GetExpandedEventsInRangeAsync(DateTime startDate, DateTime endDate)
        {
            var allEvents = await GetEventsInRangeAsync(startDate, endDate);
            var expandedEvents = new List<CalendarEvent>();

            foreach (var evt in allEvents)
            {
                if (!evt.IsRecurring)
                {
                    expandedEvents.Add(evt);
                }
                else
                {
                    expandedEvents.AddRange(ExpandRecurringEvent(evt, startDate, endDate));
                }
            }

            return expandedEvents.OrderBy(e => e.StartDate).ToList();
        }

        private List<CalendarEvent> ExpandRecurringEvent(CalendarEvent baseEvent, DateTime rangeStart, DateTime rangeEnd)
        {
            var expanded = new List<CalendarEvent>();
            var current = baseEvent.StartDate;
            var endLimit = baseEvent.RecurrenceEndDate.HasValue
                ? baseEvent.RecurrenceEndDate.Value.Date.AddDays(1).AddTicks(-1)
                : rangeEnd;

            while (current <= endLimit && current <= rangeEnd)
            {
                if (current >= rangeStart)
                {
                    var duration = baseEvent.EndDate - baseEvent.StartDate;
                    var expandedEvent = new CalendarEvent
                    {
                        Id = baseEvent.Id,
                        Title = baseEvent.Title,
                        Description = baseEvent.Description,
                        StartDate = current,
                        EndDate = current.Add(duration),
                        AllDay = baseEvent.AllDay,
                        Color = baseEvent.Color,
                        Location = baseEvent.Location,
                        ReminderMinutes = baseEvent.ReminderMinutes,
                        IsRecurring = true
                    };
                    expanded.Add(expandedEvent);
                }

                current = baseEvent.RecurrencePattern switch
                {
                    "daily" => current.AddDays(1),
                    "weekly" => current.AddDays(7),
                    "monthly" => current.AddMonths(1),
                    "yearly" => current.AddYears(1),
                    _ => current.AddDays(1)
                };
            }

            return expanded;
        }

        // CRUD Operations
        public async Task<CalendarEvent> CreateEventAsync(CalendarEvent eventData)
        {
            eventData.Id = Guid.NewGuid();
            _events.Add(eventData);
            return await Task.FromResult(eventData);
        }

        public async Task<CalendarEvent> UpdateEventAsync(CalendarEvent eventData)
        {
            var existing = _events.FirstOrDefault(e => e.Id == eventData.Id);
            if (existing != null)
            {
                _events.Remove(existing);
                _events.Add(eventData);
            }
            return await Task.FromResult(eventData);
        }

        public async Task DeleteEventAsync(string eventId)
        {
            var evt = _events.FirstOrDefault(e => e.Id.ToString() == eventId);

            if (evt != null)
            {
                _events.Remove(evt);
            }

            await Task.CompletedTask;
        }

        public async Task<CalendarEvent?> GetEventByIdAsync(string eventId)
        {
            return await Task.FromResult(_events.FirstOrDefault(e => e.Id.ToString() == eventId));
        }
    }
}
