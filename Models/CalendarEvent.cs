using System;

namespace AllesApp.Models
{
    public class CalendarEvent
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool AllDay { get; set; }
        public string? Color { get; set; }
        public string? Location { get; set; }
        public int? ReminderMinutes { get; set; }
        public bool IsRecurring { get; set; }
        public string? RecurrencePattern { get; set; }
        public DateTime? RecurrenceEndDate { get; set; }
        public DateTime CreatedAt { get; set; }
        public Guid? OwnerId { get; set; }
    }
}