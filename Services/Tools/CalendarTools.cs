using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AllesApp.Models;
using AllesApp.Services.Calendar;
using Microsoft.Extensions.Logging;

namespace AllesApp.Services.Tools
{
    public class CalendarTools : IToolHandler
    {
        private readonly CalendarService _calendar;
        private readonly ILogger<CalendarTools> _logger;

        public IReadOnlyCollection<string> SupportedToolNames => new[] { "add_calendar_event" };

        public CalendarTools(CalendarService calendar, ILogger<CalendarTools> logger)
        {
            _calendar = calendar ?? throw new ArgumentNullException(nameof(calendar));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<ToolResult> ExecuteAsync(ToolCallRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            if (string.Equals(request.Tool, "add_calendar_event", StringComparison.OrdinalIgnoreCase))
                return await HandleAddCalendarEventAsync(request.Input, cancellationToken);

                return new ToolResult { Success = false, Output = $"Unknown tool: {request.Tool}" };
        }

        private async Task<ToolResult> HandleAddCalendarEventAsync(string input, CancellationToken cancellationToken)
        {
            try
            {
                var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var input = JsonSerializer.Deserialize<AddCalendarEventRequest>(request.Input ?? "{}", opts);
                if (input == null)
                    return new ToolResult { Success = false, Output = "Ungültige Eingabedaten." };

                // Pflichtprüfungen
                if (string.IsNullOrWhiteSpace(input.Title))
                    return new ToolResult { Success = false, Output = "Feld 'title' ist erforderlich." };
                if (string.IsNullOrWhiteSpace(input.Date))
                    return new ToolResult { Success = false, Output = "Feld 'date' ist erforderlich." };

                // Datum parsen (erwartet z.B. yyyy-MM-dd)
                if (!DateTime.TryParse(input.Date, out var dateOnly))
                {
                    if (!DateTime.TryParseExact(input.Date, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out dateOnly))
                        return new ToolResult { Success = false, Output = "Datum konnte nicht geparst werden. Erwartetes Format: yyyy-MM-dd." };
                }

                DateTime start, end;
                var allDay = input.AllDay ?? false;

                if (allDay)
                {
                    start = dateOnly.Date;
                    end = dateOnly.Date.AddDays(1).AddTicks(-1);
                }
                else
                {
                    // Startzeit parsen (optional)
                    if (!string.IsNullOrWhiteSpace(input.StartTime) && TimeSpan.TryParse(input.StartTime, out var st))
                        start = dateOnly.Date.Add(st);
                    else
                        start = dateOnly.Date.AddHours(9); // Fallback: 09:00

                    // Endzeit parsen (optional) oder 1 Stunde Standard
                    if (!string.IsNullOrWhiteSpace(input.EndTime) && TimeSpan.TryParse(input.EndTime, out var et))
                        end = dateOnly.Date.Add(et);
                    else
                        end = start.AddHours(1);
                }

                // Reminder
                int? reminder = null;
                if (input.ReminderMinutes.HasValue)
                    reminder = input.ReminderMinutes;

                var evt = new CalendarEvent
                {
                    Title = input.Title.Trim(),
                    Description = input.Description,
                    StartDate = start,
                    EndDate = end,
                    AllDay = allDay,
                    Location = input.Location,
                    ReminderMinutes = reminder,
                    Color = input.Color,
                    CreatedAt = DateTime.UtcNow
                };

                var created = await _calendar.CreateEventAsync(evt);

                //Hier noch eine user freundliche antwort usw hinzufügen, z.B. "Termin erstellt: 'Meeting' am 2024-06-15 09:00 (ID: 12345)"
                return new ToolResult
                {
                    Success = true,
                    Output = $"Termin erstellt: '{created.Title}' am {FormatEventTimeRange(created)} (ID: {created.Id})"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Anlegen des Termins.");
                return new ToolResult { Success = false, Output = "Fehler beim Erstellen des Termins: " + ex.Message };
            }
        }

        private async Task<ToolResult> HandleGetCalendarEventsAsync(string input, CancellationToken cancellationToken)
        {
            try
            {
                DateTime? from = null;
                DateTime? to = null;

                if (!string.IsNullOrWhiteSpace(input))
                {
                    var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var request = JsonSerializer.Deserialize<GetCalendarEventsRequest>(input, opts);
                    if (request != null)
                    {
                        if (DateTime.TryParse(request.From, out var parsedFrom)) from = parsedFrom;
                        if (DateTime.TryParse(request.To, out var parsedTo)) to = parsedTo;
                    }
                }

                if (!from.HasValue && !to.HasValue)
                {
                    return new ToolResult { Success = false, Output = "Bitte gib mindestens ein Start- oder Enddatum an." };
                }

                var startDate = from ?? DateTime.MinValue;
                var endDate = to ?? DateTime.MaxValue;

                var events = (await _calendar.GetEventsInRangeAsync(startDate, endDate)).OrderBy(e => e.StartDate).ToList();
                if (events.Count == 0)
                {
                    return new ToolResult { Success = true, Output = "Keine Termine gefunden für den angegebenen Zeitraum." };
                }

                var lines = events.Select(e => $"- {e.Title} ({FormatEventTimeRange(e)})").ToList();
                return new ToolResult
                {
                    Success = true,
                    Output = "Termine im angegebenen Zeitraum:\n" + string.Join("\n", lines)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Abrufen der Termine.");
                return new ToolResult { Success = false, Output = "Fehler beim Abrufen der Termine: " + ex.Message };
            }
        }

        private static string FormatEventTimeRange(CalendarEvent evt)
        {
            if (evt == null) return string.Empty;

            if (evt.AllDay)
            {
                return $"{evt.StartDate:yyyy-MM-dd} bis {evt.EndDate:yyyy-MM-dd}";
            }

            return $"{evt.StartDate:yyyy-MM-dd HH:mm} - {evt.EndDate:yyyy-MM-dd HH:mm}";
        }

        private class AddCalendarEventRequest
        {
            public string Title { get; set; }
            public string Date { get; set; }
            public string StartTime { get; set; }
            public string EndTime { get; set; }
            public bool? AllDay { get; set; }
            public string Description { get; set; }
            public string Location { get; set; }
            public int? ReminderMinutes { get; set; }
            public string Color { get; set; }
        }

        private class GetCalendarEventsRequest
        {
            public string From { get; set; }
            public string To { get; set; }
        }
    }
}
