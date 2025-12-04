using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketingApp.Data;
using TicketingApp.Models;
using TicketingApp.ViewModels;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace TicketingApp.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public DashboardController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
            // License for QuestPDF (Community)
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account", new { area = "Identity" });

            var purchases = await _context.Purchases
                .Include(p => p.Event)
                .Where(p => p.GuestEmail == user.Email) // Simple matching by email for now
                .OrderByDescending(p => p.Event.Date)
                .ToListAsync();

            var upcoming = purchases.Where(p => p.Event.Date >= DateTime.UtcNow).ToList();
            var past = purchases.Where(p => p.Event.Date < DateTime.UtcNow).ToList();

            var viewModel = new DashboardViewModel
            {
                UserProfile = user,
                UpcomingTickets = upcoming,
                PastPurchases = past
            };

            if (User.IsInRole("Organizer") || User.IsInRole("Admin"))
            {
                // In a real app, we'd link events to the creator (OrganizerId).
                // For this assignment, we might assume all events or filter if we had an OrganizerId field.
                // Assuming we want to show ALL events for Admin/Organizer for now or just created ones.
                // Since Event doesn't have OrganizerId in the provided code, I'll show all events or leave it empty.
                // Let's assume we want to show all events for now as a placeholder.
                viewModel.OrganizerEvents = await _context.Events.ToListAsync();
                viewModel.TotalRevenue = viewModel.OrganizerEvents.Sum(e => (e.TicketPrice * (10000 - e.AvailableTickets))); // Rough estimate
            }

            return View(viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> UploadProfilePicture(IFormFile profilePicture)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            if (profilePicture != null && profilePicture.Length > 0)
            {
                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = Guid.NewGuid().ToString() + "_" + profilePicture.FileName;
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await profilePicture.CopyToAsync(fileStream);
                }

                user.ProfilePictureUrl = "/uploads/" + uniqueFileName;
                await _userManager.UpdateAsync(user);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> RateEvent(int purchaseId, int rating)
        {
            var purchase = await _context.Purchases.FindAsync(purchaseId);
            if (purchase == null) return NotFound();

            // Verify ownership
            var user = await _userManager.GetUserAsync(User);
            if (purchase.GuestEmail != user.Email) return Forbid();

            purchase.Rating = rating;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> DownloadTicket(int id)
        {
            var purchase = await _context.Purchases.Include(p => p.Event).FirstOrDefaultAsync(p => p.Id == id);
            if (purchase == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            if (purchase.GuestEmail != user.Email) return Forbid();

            // Generate QR Code
            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode($"Ticket:{purchase.Id}", QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrCodeData);
            var qrCodeImage = qrCode.GetGraphic(20);

            // Generate PDF
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.DefaultTextStyle(x => x.FontSize(20));

                    page.Header()
                        .Text("Event Ticket")
                        .SemiBold().FontSize(36).FontColor(Colors.Blue.Medium);

                    page.Content()
                        .PaddingVertical(1, Unit.Centimetre)
                        .Column(x =>
                        {
                            x.Item().Text($"Event: {purchase.Event.Title}");
                            x.Item().Text($"Date: {purchase.Event.Date}");
                            x.Item().Text($"Guest: {purchase.GuestName}");
                            x.Item().Text($"Quantity: {purchase.Quantity}");
                            x.Item().Image(qrCodeImage).FitArea();
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Page ");
                            x.CurrentPageNumber();
                        });
                });
            });

            var stream = new MemoryStream();
            document.GeneratePdf(stream);
            stream.Position = 0;

            return File(stream, "application/pdf", $"Ticket_{purchase.Id}.pdf");
        }
    }
}
