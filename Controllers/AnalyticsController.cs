using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketingApp.Data;

namespace TicketingApp.Controllers
{
    [Authorize(Roles = "Admin,Organizer")]
    public class AnalyticsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AnalyticsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetSalesData()
        {
            // Chart 1: Sales by Category
            var salesByCategory = await _context.Purchases
                .Include(p => p.Event)
                .GroupBy(p => p.Event.Category)
                .Select(g => new { Category = g.Key, Count = g.Sum(p => p.Quantity) })
                .ToListAsync();

            // Chart 2: Revenue per Month (Last 12 months)
            var revenuePerMonth = await _context.Purchases
                .Where(p => p.PurchaseDate >= DateTime.UtcNow.AddMonths(-12))
                .GroupBy(p => new { p.PurchaseDate.Year, p.PurchaseDate.Month })
                .Select(g => new { 
                    Month = $"{g.Key.Year}-{g.Key.Month:D2}", 
                    Revenue = g.Sum(p => p.TotalCost) 
                })
                .OrderBy(x => x.Month)
                .ToListAsync();

            return Json(new { salesByCategory, revenuePerMonth });
        }

        [HttpGet]
        public async Task<IActionResult> GetTopEvents()
        {
            // Top 5 Best-Selling Events
            var topEvents = await _context.Purchases
                .Include(p => p.Event)
                .GroupBy(p => p.Event.Title)
                .Select(g => new { 
                    Event = g.Key, 
                    TicketsSold = g.Sum(p => p.Quantity),
                    Revenue = g.Sum(p => p.TotalCost)
                })
                .OrderByDescending(x => x.TicketsSold)
                .Take(5)
                .ToListAsync();

            return Json(topEvents);
        }
    }
}
