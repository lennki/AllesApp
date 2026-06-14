using System;

namespace AllesApp.Models.Dto
{
    public class CreateTaskDto
    {
        public string Title { get; set; }
        public string? Description { get; set; }
        public Guid UserId { get; set; }
        public Guid? AssignedToUserId { get; set; }
        public Guid? AssignedToGroupId { get; set; }
        public DateTime? DueAt { get; set; }
    }
}