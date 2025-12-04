using Microsoft.AspNetCore.Identity;

namespace TicketingApp.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
        public string? PhoneNumber2 { get; set; }   // optional second phone
        public DateTime? DateOfBirth { get; set; }
        public string? ProfilePictureUrl { get; set; }
    }
}