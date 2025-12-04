using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace TicketingApp.Services
{
    public class EmailSender : IEmailSender
    {
        private readonly ILogger<EmailSender> _logger;

        public EmailSender(ILogger<EmailSender> logger)
        {
            _logger = logger;
        }

        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            _logger.LogInformation(
                "EMAIL CONFIRMATION TO {Email}. Subject: {Subject}. Body: {Body}",
                email, subject, htmlMessage);

            // No real email – just log it for the assignment
            return Task.CompletedTask;
        }
    }
}