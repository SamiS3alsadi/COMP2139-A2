using Microsoft.AspNetCore.Mvc;

namespace TicketingApp.Controllers
{
    public class ErrorController : Controller
    {
        [Route("Error/404")]
        public IActionResult Page404()
        {
            return View();
        }

        [Route("Error/500")]
        public IActionResult Page500()
        {
            return View();
        }
    }
}
