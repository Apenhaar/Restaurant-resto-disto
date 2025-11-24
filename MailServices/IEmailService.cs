using Restaurant.MailServices;
using System.Threading.Tasks;

namespace Restaurant.MailServices
{
    public interface IEmailService
    {
        Task<EmailSendResult> SendAsync(string to, string subject, string htmlBody);
    }

    public record EmailSendResult(bool IsSuccess, string? MessageId = null, string? ErrorMessage = null);
}