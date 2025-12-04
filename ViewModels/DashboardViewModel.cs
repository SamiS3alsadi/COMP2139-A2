using TicketingApp.Models;

namespace TicketingApp.ViewModels
{
    public class DashboardViewModel
    {
        public ApplicationUser? UserProfile { get; set; }
        public List<Purchase> UpcomingTickets { get; set; } = new();
        public List<Purchase> PastPurchases { get; set; } = new();
        public List<Event> OrganizerEvents { get; set; } = new();
        public decimal TotalRevenue { get; set; }
    }
}
