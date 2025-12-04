using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

using TicketingApp.Data;
using TicketingApp.Models;

namespace TicketingApp.Controllers
{
    [Route("purchases")]
    [Authorize]
    public class PurchasesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PurchasesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /purchases
        [HttpGet("")]
        public async Task<IActionResult> Index(int? eventId)
        {
            if (eventId == null)
            {
                var allPurchases = await _context.Purchases
                    .Include(p => p.Event)
                    .OrderByDescending(p => p.PurchaseDate)
                    .ToListAsync();

                return View(allPurchases);
            }

            var ev = await _context.Events.FindAsync(eventId);
            if (ev == null) return NotFound();

            ViewBag.Event = ev;

            var purchases = await _context.Purchases
                .Include(p => p.Event)
                .Where(p => p.EventId == eventId)
                .OrderByDescending(p => p.PurchaseDate)
                .ToListAsync();

            return View(purchases);
        }

        // GET: /purchases/create/{eventId}
        [HttpGet("create/{eventId:int}")]
        public async Task<IActionResult> Create(int eventId)
        {
            var ev = await _context.Events.FindAsync(eventId);
            if (ev == null) return NotFound();

            ViewBag.Event = ev;
            return View(new Purchase { EventId = eventId });
        }

        // POST: /purchases/create/{eventId}
        [HttpPost("create/{eventId:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int eventId, [Bind("EventId,GuestName,GuestEmail,Quantity")] Purchase purchase)
        {
            // ensure the route id wins
            purchase.EventId = eventId;

            var ev = await _context.Events.FindAsync(eventId);
            if (ev == null) return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.Event = ev;
                return View(purchase);
            }

            // basic guardrails
            if (purchase.Quantity <= 0)
            {
                ModelState.AddModelError("Quantity", "Quantity must be at least 1.");
                ViewBag.Event = ev;
                return View(purchase);
            }
            if (purchase.Quantity > ev.AvailableTickets)
            {
                ModelState.AddModelError("Quantity", $"Only {ev.AvailableTickets} tickets left.");
                ViewBag.Event = ev;
                return View(purchase);
            }

            purchase.TotalCost = purchase.Quantity * ev.TicketPrice;
            purchase.PurchaseDate = DateTime.UtcNow; // UTC for PostgreSQL timestamptz

            ev.AvailableTickets -= purchase.Quantity;
            _context.Purchases.Add(purchase);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = purchase.Id });
        }

        // GET: /purchases/details/{id}
        [HttpGet("details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var purchase = await _context.Purchases
                .Include(p => p.Event)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (purchase == null) return NotFound();

            return View(purchase);
        }
    }
}