using Microsoft.AspNetCore.Mvc;

namespace TicketingApp.Controllers
{
    public class Home1Controller : Controller
    {
        public IActionResult Index() => View();

        public IActionResult About() => View();
        [HttpGet]
        public IActionResult Search(string? query, string? type)
        {
            // default to Events if nothing selected
            type = string.IsNullOrWhiteSpace(type) ? "Events" : type;

            // normalize query string
            var q = string.IsNullOrWhiteSpace(query) ? null : query;

            // If user selected Purchases, forward to PurchasesController.Index?q=
            if (string.Equals(type, "Purchases", StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Index", "Purchases", new { q });

            // Otherwise go to EventsController.Index?q= (default)
            return RedirectToAction("Index", "Events", new { q });
        }

        [HttpGet("Home1/NotFound")]
        [ActionName("NotFound")]
        public IActionResult NotFoundPage()
        {
            return View("NotFound");
        }
    }
}