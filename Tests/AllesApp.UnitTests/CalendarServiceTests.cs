#if UNITTESTS
using System;
using System.Linq;
using System.Threading.Tasks;
using AllesApp.Models;
using AllesApp.Services.Calendar;
using Xunit;

namespace AllesApp.UnitTests
{
    public class CalendarServiceTests
    {
        [Fact]
        public async Task CreateEventAsync_AddsEvent()
        {
            var service = new CalendarService();

            var evt = new CalendarEvent
            {
                Title = "Test",
                StartDate = DateTime.Today.AddHours(9),
                EndDate = DateTime.Today.AddHours(10)
            };

            var created = await service.CreateEventAsync(evt);

            Assert.NotEqual(Guid.Empty, created.Id);

            var fetched = await service.GetEventByIdAsync(created.Id.ToString());
            Assert.NotNull(fetched);
            Assert.Equal("Test", fetched!.Title);
        }

        [Fact]
        public async Task GetEventsInRangeAsync_ReturnsEvents()
        {
            var service = new CalendarService();

            var evt1 = new CalendarEvent
            {
                Title = "A",
                StartDate = new DateTime(2025, 1, 1, 9, 0, 0),
                EndDate = new DateTime(2025, 1, 1, 10, 0, 0)
            };

            var evt2 = new CalendarEvent
            {
                Title = "B",
                StartDate = new DateTime(2025, 2, 1, 9, 0, 0),
                EndDate = new DateTime(2025, 2, 1, 10, 0, 0)
            };

            await service.CreateEventAsync(evt1);
            await service.CreateEventAsync(evt2);

            var list = await service.GetEventsInRangeAsync(new DateTime(2025,1,1), new DateTime(2025,1,2));
            Assert.Single(list);
            Assert.Equal("A", list.First().Title);
        }

        [Fact]
        public async Task GetEventsByDayAsync_ReturnsEventsForDay()
        {
            var service = new CalendarService();

            var evt = new CalendarEvent
            {
                Title = "DayEvent",
                StartDate = new DateTime(2025, 3, 3, 8, 0, 0),
                EndDate = new DateTime(2025, 3, 3, 9, 0, 0)
            };

            await service.CreateEventAsync(evt);

            var list = await service.GetEventsByDayAsync(new DateTime(2025,3,3));
            Assert.Single(list);
            Assert.Equal("DayEvent", list.First().Title);
        }

        [Fact]
        public async Task GetExpandedEventsInRangeAsync_ExpandsRecurringDaily()
        {
            var service = new CalendarService();

            var baseEvent = new CalendarEvent
            {
                Title = "Recurring",
                StartDate = new DateTime(2025, 4, 1, 9, 0, 0),
                EndDate = new DateTime(2025, 4, 1, 10, 0, 0),
                IsRecurring = true,
                RecurrencePattern = "daily",
                RecurrenceEndDate = new DateTime(2025, 4, 3)
            };

            await service.CreateEventAsync(baseEvent);

            var expanded = await service.GetExpandedEventsInRangeAsync(new DateTime(2025,4,1), new DateTime(2025,4,4));

            // occurrences: 4/1, 4/2, 4/3 -> 3 occurrences
            Assert.True(expanded.Count >= 3);
            Assert.Contains(expanded, e => e.StartDate.Date == new DateTime(2025,4,2));
        }

        [Fact]
        public async Task UpdateEventAsync_UpdatesEvent()
        {
            var service = new CalendarService();

            var evt = new CalendarEvent
            {
                Title = "Orig",
                StartDate = DateTime.Today.AddHours(1),
                EndDate = DateTime.Today.AddHours(2)
            };

            var created = await service.CreateEventAsync(evt);
            created.Title = "Updated";

            var updated = await service.UpdateEventAsync(created);
            var fetched = await service.GetEventByIdAsync(updated.Id.ToString());

            Assert.NotNull(fetched);
            Assert.Equal("Updated", fetched!.Title);
        }

        [Fact]
        public async Task DeleteEventAsync_RemovesEvent()
        {
            var service = new CalendarService();

            var evt = new CalendarEvent
            {
                Title = "ToDelete",
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddHours(1)
            };

            var created = await service.CreateEventAsync(evt);
            await service.DeleteEventAsync(created.Id.ToString());

            var fetched = await service.GetEventByIdAsync(created.Id.ToString());
            Assert.Null(fetched);
        }
    }
}
#endif
