using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;

namespace Restaurant.MailServices
{
    public class ResendEmailService : IEmailService
    {
        private readonly HttpClient _http;
        private readonly ResendOptions _options;

        public ResendEmailService(HttpClient http, IOptions<ResendOptions> options)
        {
            _http = http;
            _options = options.Value ?? throw new ArgumentNullException(nameof(options));
            if (!string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
            }
        }

        public async Task<EmailSendResult> SendAsync(string to, string subject, string htmlBody)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(to);
                if (addr.Address != to) return new EmailSendResult(false, null, "Invalid recipient address");
            }
            catch
            {
                return new EmailSendResult(false, null, "Invalid recipient address");
            }

            var payload = new
            {
                from = _options.From,
                to,
                subject,
                html = htmlBody
            };

            var json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _http.PostAsync("https://api.resend.com/emails", content);

            var body = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                try
                {
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.TryGetProperty("id", out var idProp))
                    {
                        return new EmailSendResult(true, idProp.GetString());
                    }
                }
                catch { }

                return new EmailSendResult(true, null);
            }

            return new EmailSendResult(false, null, $"HTTP {(int)response.StatusCode}: {body}");
        }
    }
}