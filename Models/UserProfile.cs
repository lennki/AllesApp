using System;

namespace AllesApp.Models
{
    public class UserProfile
    {
        public string ProfilePicture { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Email { get; set; }
        public string Location { get; set; }
        public DateTime DateOfBirth { get; set; }
    }
}