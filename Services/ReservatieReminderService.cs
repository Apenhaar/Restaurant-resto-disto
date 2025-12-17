using System.Linq.Expressions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Restaurant.Data.UnitOfWork;
using Restaurant.Models;
using System.Text.RegularExpressions;
using System.Net;

namespace Restaurant.Services
{
    public class ReservatieReminderService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ReservatieReminderService> _logger;
        private readonly TimeSpan _interval = TimeSpan.FromHours(1);

        public ReservatieReminderService(IServiceScopeFactory scopeFactory, ILogger<ReservatieReminderService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("ReservatieReminderService started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                    var mailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                    var context = scope.ServiceProvider.GetRequiredService<RestaurantContext>();

                    var today = DateTime.UtcNow.Date;
                    var cutoff = DateTime.UtcNow.AddDays(7).Date;

                    var due = await uow.Reservaties.Find(
                        r => r.NeedsReminder && r.WelkomstmailVerstuurdOp == null && r.Datum >= today && r.Datum <= cutoff,
                        r => r.CustomUser,
                        r => r.Tijdslot
                    );

                    foreach (var r in due)
                    {
                        try
                        {
                            var user = r.CustomUser;
                            if (user == null || string.IsNullOrWhiteSpace(user.Email))
                            {
                                _logger.LogWarning("Reservatie {Id} missing user/email, skipping reminder.", r.Id);
                                continue;
                            }

                            var templates = await uow.Mails.GetAllAsync();
                            var welcomeTemplate = templates.FirstOrDefault(t =>
                                !string.IsNullOrWhiteSpace(t.Naam) &&
                                t.Naam.Equals("WelkomstMail", StringComparison.OrdinalIgnoreCase));

                            var tijdslotNaam = r.Tijdslot?.Naam ?? string.Empty;
                            string defaultSubject = "Welkom bij onze service!";
                            string defaultBody = $"Hallo [VOORNAAM],\r\n\r\nDit is een herinnering voor je reservatie op {r.Datum:dd/MM/yyyy} om {tijdslotNaam}.";

                            string subject = !string.IsNullOrWhiteSpace(welcomeTemplate?.Onderwerp) ? welcomeTemplate.Onderwerp! : defaultSubject;
                            string bodyTemplate = !string.IsNullOrWhiteSpace(welcomeTemplate?.Body) ? welcomeTemplate.Body! : defaultBody;

                            bodyTemplate = NormalizeEscapedNewlines(bodyTemplate);

                            string body = bodyTemplate
                                .Replace("[VOORNAAM]", user.Voornaam ?? "Gebruiker")
                                .Replace("[ACHTERNAAM]", user.Achternaam ?? "")
                                .Replace("[DATUM]", r.Datum.ToString("dd/MM/yyyy"))
                                .Replace("[TIJD]", tijdslotNaam)
                                .Replace("[AANTAL]", r.AantalPersonen.ToString());

                            var result = await mailService.SendAsync(user.Email, subject, body);

                            r.WelkomstmailVerstuurdOp = DateTime.UtcNow;
                            r.NeedsReminder = false;

                            context.SentEmails.Add(new SentEmail
                            {
                                Ontvanger = user.Email,
                                Onderwerp = subject,
                                VerzendDatum = DateTime.UtcNow,
                                IsSuccessful = result?.IsSuccess ?? false
                            });

                            await uow.SaveChangesAsync();

                            _logger.LogInformation("Reminder sent for reservatie {Id} to {Email} (success: {Success})", r.Id, user.Email, result?.IsSuccess ?? false);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Failed sending reminder for reservatie {Id}", r.Id);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "ReservatieReminderService loop error");
                }

                await Task.Delay(_interval, stoppingToken);
            }

            _logger.LogInformation("ReservatieReminderService stopping.");
        }

        private static string NormalizeEscapedNewlines(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            input = input.Replace("\\r\\n", "\r\n").Replace("\\n", "\n").Replace("\\r", "\r");
            input = input.Replace("\\\\r\\\\n", "\r\n").Replace("\\\\n", "\n").Replace("\\\\r", "\r");
            input = input.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");
            return input;
        }
    }
}