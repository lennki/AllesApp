using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AllesApp.Models;
using AllesApp.Services.Supabase;

namespace AllesApp.Services.Calendar
{
    public class CalendarService
    {
        private readonly List<CalendarEvent> _events = new();
        private readonly SupabaseRepository<EventItem>? _repo;

        public CalendarService(SupabaseRepository<EventItem>? repo = null)
        {
            _repo = repo;

            // Wenn kein Supabase-Repository vorhanden ist, nutze weiterhin die Dummy-Daten
            // (nur Fallback für lokale Entwicklung). Wenn Supabase konfiguriert ist,
            // werden echte Events zur Laufzeit vom Repository geladen.
            if (_repo == null)
            {
                InitializeDummyData();
            }
        }

        private void InitializeDummyData()
        {
            var today = DateTime.Today;

            _events.AddRange(new[]
            {
                new CalendarEvent
                {
                    Id = Guid.NewGuid(),
                    Title = "Team Meeting",
                    Description = "Weekly sync with the team",
                    StartDate = today.AddHours(10),
                    EndDate = today.AddHours(11),
                    Color = "#3498db",
                    Location = "Conference Room A"
                },
                new CalendarEvent
                {
                    Id = Guid.NewGuid(),
                    Title = "Project Deadline",
                    Description = "Final submission",
                    StartDate = today.AddDays(3),
                    EndDate = today.AddDays(3),
                    AllDay = true,
                    Color = "#e74c3c"
                },
                new CalendarEvent
                {
                    Id = Guid.NewGuid(),
                    Title = "Code Review",
                    StartDate = today.AddDays(1).AddHours(14),
                    EndDate = today.AddDays(1).AddHours(15),
                    Color = "#9b59b6",
                    Location = "Online"
                },
                new CalendarEvent
                {
                    Id = Guid.NewGuid(),
                    Title = "Daily Standup",
                    IsRecurring = true,
                    RecurrencePattern = "daily",
                    RecurrenceEndDate = today.AddDays(30),
                    StartDate = today.AddHours(9),
                    EndDate = today.AddHours(9).AddMinutes(15),
                    Color = "#2ecc71"
                },
                new CalendarEvent
                {
                    Id = Guid.NewGuid(),
                    Title = "Lunch Break",
                    StartDate = today.AddHours(12),
                    EndDate = today.AddHours(13),
                    Color = "#f39c12"
                }
            });
        }

        // Mapping: EventItem -> CalendarEvent
        private CalendarEvent MapFromEventItem(EventItem item)
        {
            return new CalendarEvent
            {
                Id = item.Id,
                Title = item.Title,
                Description = item.Description,
                StartDate = item.Start,
                EndDate = item.End,
                Location = item.OwnerGroupId != null ? $"Group: {item.OwnerGroupId}" : $"User: {item.OwnerUserId}"
                // Farbe, Erinnerungen und Recurrence-Felder sind in EventItem nicht vorhanden
            };
        }

        // Mapping: CalendarEvent -> EventItem (für Create/Update bei Supabase)
        private EventItem MapToEventItem(CalendarEvent evt)
        {
            return new EventItem
            {
                Id = evt.Id,
                Title = evt.Title ?? string.Empty,
                Description = evt.Description,
                Start = evt.StartDate,
                End = evt.EndDate,
                OwnerUserId = Guid.Empty // optional: setzen nach Bedarf / durch UI
            };
        }

        // Get events for a specific date range
        public async Task<List<CalendarEvent>> GetEventsInRangeAsync(DateTime startDate, DateTime endDate)
        {
            if (_repo != null)
            {
                var items = await _repo.GetAllAsync();
                var list = items
                    .Where(i => i.Start.Date <= endDate.Date && i.End.Date >= startDate.Date)
                    .Select(MapFromEventItem)
                    .ToList();
                return list;
            }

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
            var endLimit = baseEvent.RecurrenceEndDate ?? rangeEnd;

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
            if (_repo != null)
            {
                var item = MapToEventItem(eventData);
                // Ensure id is set by repository (Supabase will return created row with id)
                var created = await _repo.AddAsync(item);
                return MapFromEventItem(created);
            }

            eventData.Id = Guid.NewGuid();
            _events.Add(eventData);
            return await Task.FromResult(eventData);
        }

        public async Task<CalendarEvent> UpdateEventAsync(CalendarEvent eventData)
        {
            if (_repo != null)
            {
                var item = MapToEventItem(eventData);
                var updated = await _repo.UpdateAsync(eventData.Id, item);
                return MapFromEventItem(updated);
            }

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
            if (_repo != null)
            {
                if (Guid.TryParse(eventId, out var guid))
                {
                    await _repo.DeleteAsync(guid);
                }
                return;
            }

            var evt = _events.FirstOrDefault(e => e.Id.ToString() == eventId);

            if (evt != null)
            {
                _events.Remove(evt);
            }

            await Task.CompletedTask;
        }

        public async Task<CalendarEvent?> GetEventByIdAsync(string eventId)
        {
            if (_repo != null)
            {
                if (Guid.TryParse(eventId, out var guid))
                {
                    var item = await _repo.GetAsync(guid);
                    return item == null ? null : MapFromEventItem(item);
                }

                return null;
            }

            return await Task.FromResult(_events.FirstOrDefault(e => e.Id.ToString() == eventId));
        }
    }
}