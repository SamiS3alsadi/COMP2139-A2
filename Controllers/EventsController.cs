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
    // Base route: /events
    [Route("[controller]")]
    [Authorize]
    public class EventsController : Controller
    {
        private readonly ApplicationDbContext _db;
        public EventsController(ApplicationDbContext db) => _db = db;

        // GET /events
        [HttpGet("")]
        [AllowAnonymous]
        public async Task<IActionResult> Index(
            string? q, string? category, string? sort,
            DateTime? from, DateTime? to, string? availability)
        {
            // Make query DateTimes UTC so Npgsql works with timestamptz
            if (from.HasValue && from.Value.Kind == DateTimeKind.Unspecified)
                from = DateTime.SpecifyKind(from.Value, DateTimeKind.Utc);
            if (to.HasValue && to.Value.Kind == DateTimeKind.Unspecified)
                to = DateTime.SpecifyKind(to.Value, DateTimeKind.Utc);

            var queryable = _db.Events.AsQueryable();

            // search
            if (!string.IsNullOrWhiteSpace(q))
                queryable = queryable.Where(e => e.Title.Contains(q));

            // filter by category
            if (!string.IsNullOrWhiteSpace(category))
                queryable = queryable.Where(e => e.Category == category);

            // date range
            if (from.HasValue) queryable = queryable.Where(e => e.Date >= from.Value);
            if (to.HasValue)   queryable = queryable.Where(e => e.Date <= to.Value);

            // availability
            if (availability == "available") queryable = queryable.Where(e => e.AvailableTickets > 0);
            if (availability == "soldout")   queryable = queryable.Where(e => e.AvailableTickets <= 0);

            // sort
            queryable = sort switch
            {
                "title" => queryable.OrderBy(e => e.Title),
                "date"  => queryable.OrderBy(e => e.Date),
                "price" => queryable.OrderBy(e => e.TicketPrice),
                _       => queryable.OrderByDescending(e => e.Id)
            };

            // data for filters / view
            ViewBag.Query = q;
            ViewBag.Category = category;
            ViewBag.From = from?.ToString("yyyy-MM-ddTHH:mm");
            ViewBag.To = to?.ToString("yyyy-MM-ddTHH:mm");
            ViewBag.Sort = sort;
            ViewBag.Availability = availability;

            ViewBag.Categories = await _db.Events
                .Select(e => e.Category)
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            var list = await queryable.ToListAsync();

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return PartialView("_EventPartial", list);
            }

            return View(list);
        }

        // GET /events/details/5
        [HttpGet("Details/{id:int}")]
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == id);
            return ev == null ? NotFound() : View(ev);
        }

        // GET /events/create
        [HttpGet("Create")]
        [Authorize(Roles = "Admin,Organizer")]
        public IActionResult Create() => View(new Event());

        // POST /events/create
        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Organizer")]
        public async Task<IActionResult> Create([Bind("Title,Category,Date,TicketPrice,AvailableTickets")] Event ev)
        {
            if (!ModelState.IsValid) return View(ev);

            if (ev.Date.Kind == DateTimeKind.Unspecified)
                ev.Date = DateTime.SpecifyKind(ev.Date, DateTimeKind.Utc);

            ev.CreatedAt = DateTime.UtcNow;

            _db.Events.Add(ev);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET /events/edit/5
        [HttpGet("Edit/{id:int}")]
        [Authorize(Roles = "Admin,Organizer")]
        public async Task<IActionResult> Edit(int id)
        {
            var ev = await _db.Events.FindAsync(id);
            return ev == null ? NotFound() : View(ev);
        }

        // POST /events/edit/5
        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Organizer")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Title,Category,Date,TicketPrice,AvailableTickets,CreatedAt")] Event ev)
        {
            if (id != ev.Id) return NotFound();
            if (!ModelState.IsValid) return View(ev);

            if (ev.Date.Kind == DateTimeKind.Unspecified)
                ev.Date = DateTime.SpecifyKind(ev.Date, DateTimeKind.Utc);

            try
            {
                _db.Events.Update(ev);
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _db.Events.AnyAsync(e => e.Id == id)) return NotFound();
                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        // GET /events/delete/5
        [HttpGet("Delete/{id:int}")]
        [Authorize(Roles = "Admin,Organizer")]
        public async Task<IActionResult> Delete(int id)
        {
            var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == id);
            return ev == null ? NotFound() : View(ev);
        }

        // POST /events/delete/5
        [HttpPost("Delete/{id:int}")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Organizer")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var ev = await _db.Events.FindAsync(id);
            if (ev != null)
            {
                _db.Events.Remove(ev);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
        // POST /events/like/5
        [HttpPost("Like/{id:int}")]
        [AllowAnonymous]
        [IgnoreAntiforgeryToken] // For simple AJAX demo without complex token handling
        public async Task<IActionResult> Like(int id)
        {
            var ev = await _db.Events.FindAsync(id);
            if (ev == null) return NotFound();

            ev.Likes++;
            await _db.SaveChangesAsync();

            return Json(new { likes = ev.Likes });
        }
    }
}