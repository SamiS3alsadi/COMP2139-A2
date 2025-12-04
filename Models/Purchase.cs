using System;
using System.ComponentModel.DataAnnotations;

namespace TicketingApp.Models
{
    public class Purchase
    {
        public int Id { get; set; }

        [Required]
        public int EventId { get; set; }
        public Event? Event { get; set; }

        [Required, StringLength(60)]
        public string GuestName { get; set; } = "";

        [Required, EmailAddress]
        public string GuestEmail { get; set; } = "";

        [Range(1, 20)]// nicer default
        public int Quantity { get; set; } = 1;         

        [DataType(DataType.Currency)]
        [Display(Name = "Total Cost")]
        public decimal TotalCost { get; set; }

        [Display(Name = "Purchased At")]
        public DateTime PurchaseDate { get; set; } = DateTime.UtcNow;

        [Range(1, 5)]
        public int? Rating { get; set; }
    }
}