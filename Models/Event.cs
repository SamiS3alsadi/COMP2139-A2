using System;
using System.ComponentModel.DataAnnotations;

namespace TicketingApp.Models
{
    public class Event
    {
        public int Id { get; set; }

        [Required, StringLength(80)]
        public string Title { get; set; } = string.Empty;

        [StringLength(40)]
        public string? Category { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime Date { get; set; } = DateTime.UtcNow;   // sensible default

        [Range(0, 10000)]
        [Display(Name = "Ticket Price")]
        [DisplayFormat(DataFormatString = "{0:0.00}", ApplyFormatInEditMode = false)]
        public decimal TicketPrice { get; set; }

        [Range(0, int.MaxValue)]
        [Display(Name = "Available Tickets")]
        public int AvailableTickets { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int Likes { get; set; }
    }
}