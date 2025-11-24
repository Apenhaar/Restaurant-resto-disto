using Restaurant.MailServices;

namespace Restaurant.MailServices
{
    public class ResendOptions
    {
        public string ApiKey { get; set; } = string.Empty;
        public string From { get; set; } = string.Empty;
    }
}