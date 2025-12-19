using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Restaurant.Models;

namespace Restaurant.Data
{
    public static class SeedData
    {
        private const string DEFAULT_PASSWORD = "Test123.";

        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            var userManager = serviceProvider.GetRequiredService<UserManager<CustomUser>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var context = serviceProvider.GetRequiredService<RestaurantContext>();

            Console.WriteLine("=== Start seed data initialisatie ===");

            await EnsureRolesAsync(roleManager);
            await CreateTestAccountsAsync(userManager, context);
            await CreateFakeReservatiesAsync(userManager, context);

            Console.WriteLine("=== Seed data volledig geladen ===");
        }

        private static async Task EnsureRolesAsync(RoleManager<IdentityRole> roleManager)
        {
            Console.WriteLine("[ROLLEN] Controleer rollen...");

            string[] roleNames = { "Eigenaar", "Kok", "Ober", "Zaalverantwoordelijke", "Klant" };

            foreach (var roleName in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                    Console.WriteLine($"  [OK] Rol '{roleName}' aangemaakt");
                }
            }
        }

        private static async Task CreateTestAccountsAsync(UserManager<CustomUser> userManager, RestaurantContext context)
        {
            Console.WriteLine("[ACCOUNTS] Maak test accounts aan...");

            var belgie = await context.Landen
                .FirstOrDefaultAsync(l => l.Naam == "België" && l.Actief);
            int landId = belgie?.Id ?? 1;

            var testAccounts = new[]
            {
                new { Email = "eigenaar@restodisto.be", Voornaam = "Test", Achternaam = "Eigenaar", Rol = "Eigenaar" },
                new { Email = "kok@restodisto.be", Voornaam = "Test", Achternaam = "Kok", Rol = "Kok" },
                new { Email = "ober@restodisto.be", Voornaam = "Test", Achternaam = "Ober", Rol = "Ober" },
                new { Email = "zaalverantwoordelijke@restodisto.be", Voornaam = "Test", Achternaam = "Zaalverantwoordelijke", Rol = "Zaalverantwoordelijke" },
                new { Email = "delivered@resend.dev", Voornaam = "Test", Achternaam = "Klant", Rol = "Klant" }
            };

            foreach (var account in testAccounts)
            {
                var existingUser = await userManager.FindByEmailAsync(account.Email);

                if (existingUser == null)
                {
                    var user = new CustomUser
                    {
                        UserName = account.Email,
                        Email = account.Email,
                        EmailConfirmed = true,
                        Voornaam = account.Voornaam,
                        Achternaam = account.Achternaam,
                        Adres = "Teststraat",
                        Huisnummer = "1",
                        Postcode = "2440",
                        Gemeente = "Geel",
                        LandId = landId,
                        PhoneNumber = "0412345678",
                        Actief = true
                    };

                    var result = await userManager.CreateAsync(user, DEFAULT_PASSWORD);

                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(user, account.Rol);
                        Console.WriteLine($"  [OK] '{account.Email}' -> Rol: {account.Rol}");
                    }
                    else
                    {
                        Console.WriteLine($"  [ERROR] Fout bij '{account.Email}': {string.Join(", ", result.Errors.Select(e => e.Description))}");
                    }
                }
                else
                {
                    Console.WriteLine($"  [SKIP] '{account.Email}' bestaat al");
                }
            }
        }

        private static async Task CreateFakeReservatiesAsync(UserManager<CustomUser> userManager, RestaurantContext context)
        {
            Console.WriteLine("[RESERVATIES] Maak fake reservaties aan...");

            var testKlant = await userManager.FindByEmailAsync("delivered@resend.dev");
            if (testKlant == null)
            {
                Console.WriteLine("  [WARNING] Test klant niet gevonden");
                return;
            }

            var tijdsloten = await context.Tijdslots.Where(t => t.Actief).ToListAsync();
            if (!tijdsloten.Any())
            {
                Console.WriteLine("  [WARNING] Geen actieve tijdsloten");
                return;
            }

            var fakeReservaties = new[]
            {
                // November 2025
                new { Datum = new DateTime(2025, 11, 2), AantalPersonen = 2, Sterren = 5, Review = "Fantastisch eten en uitstekende service!", OpHomepage = true },
                new { Datum = new DateTime(2025, 11, 5), AantalPersonen = 4, Sterren = 4, Review = "Zeer tevreden, alleen wachttijd was wat lang.", OpHomepage = false },
                new { Datum = new DateTime(2025, 11, 8), AantalPersonen = 3, Sterren = 5, Review = "Perfect restaurant voor een gezellige avond!", OpHomepage = true },
                new { Datum = new DateTime(2025, 11, 12), AantalPersonen = 2, Sterren = 4, Review = "Goede kwaliteit, aangenaam interieur.", OpHomepage = false },
                new { Datum = new DateTime(2025, 11, 15), AantalPersonen = 6, Sterren = 5, Review = "Ideaal voor familie uitjes, iedereen genoot!", OpHomepage = false },
                new { Datum = new DateTime(2025, 11, 18), AantalPersonen = 4, Sterren = 3, Review = "Eten was prima maar service kon beter.", OpHomepage = false },
                new { Datum = new DateTime(2025, 11, 22), AantalPersonen = 5, Sterren = 5, Review = "Altijd een plezier om hier te komen!", OpHomepage = true },
                new { Datum = new DateTime(2025, 11, 25), AantalPersonen = 2, Sterren = 4, Review = "Fijne romantische setting en lekkere wijn.", OpHomepage = false },
                new { Datum = new DateTime(2025, 11, 28), AantalPersonen = 3, Sterren = 5, Review = "Beste restaurant in de streek!", OpHomepage = false },
                
                // December 2025
                new { Datum = new DateTime(2025, 12, 1), AantalPersonen = 4, Sterren = 4, Review = "Gezellige sfeer en vers bereid eten.", OpHomepage = false },
                new { Datum = new DateTime(2025, 12, 3), AantalPersonen = 2, Sterren = 5, Review = "Heerlijke gerechten, zeer aan te raden!", OpHomepage = false },
                new { Datum = new DateTime(2025, 12, 6), AantalPersonen = 8, Sterren = 5, Review = "Perfect voor grote groepen, top organisatie!", OpHomepage = false },
                new { Datum = new DateTime(2025, 12, 8), AantalPersonen = 3, Sterren = 4, Review = "Goed eten maar dessert kon beter.", OpHomepage = false },
                new { Datum = new DateTime(2025, 12, 10), AantalPersonen = 2, Sterren = 5, Review = "Romantisch diner was onvergetelijk!", OpHomepage = false },
                new { Datum = new DateTime(2025, 12, 12), AantalPersonen = 5, Sterren = 4, Review = "Vriendelijk personeel en smakelijk eten.", OpHomepage = false },
                new { Datum = new DateTime(2025, 12, 14), AantalPersonen = 4, Sterren = 5, Review = "Geweldige keuken, zeker een aanrader!", OpHomepage = false },
                new { Datum = new DateTime(2025, 12, 15), AantalPersonen = 6, Sterren = 4, Review = "Goede ervaring, kinderen vonden het ook leuk.", OpHomepage = false },
                new { Datum = new DateTime(2025, 12, 16), AantalPersonen = 3, Sterren = 5, Review = "Top kwaliteit en perfecte bediening!", OpHomepage = false },
                new { Datum = new DateTime(2025, 12, 17), AantalPersonen = 2, Sterren = 4, Review = "Fijne ambiance en lekkere gerechten.", OpHomepage = false },
                new { Datum = new DateTime(2025, 12, 18), AantalPersonen = 4, Sterren = 5, Review = "Gisteravond genoten van heerlijk eten!", OpHomepage = false }
            };

            int aangemaakt = 0;
            var random = new Random();

            foreach (var fake in fakeReservaties)
            {
                var bestaand = await context.Reservaties
                    .FirstOrDefaultAsync(r => r.KlantId == testKlant.Id && r.Datum == fake.Datum);

                if (bestaand == null)
                {
                    var randomTijdslot = tijdsloten[random.Next(tijdsloten.Count)];

                    var reservatie = new Reservatie
                    {
                        KlantId = testKlant.Id,
                        Datum = fake.Datum,
                        AantalPersonen = fake.AantalPersonen,
                        TijdSlotId = randomTijdslot.Id,
                        Betaald = true,
                        IsAanwezig = true,
                        CreatedAt = fake.Datum.AddDays(-5),
                        EvaluatieAantalSterren = fake.Sterren,
                        EvaluatieOpmerkingen = fake.Review,
                        ToonOpHomepage = fake.OpHomepage,
                        NeedsReminder = false,
                        Opmerking = null
                    };

                    context.Reservaties.Add(reservatie);
                    aangemaakt++;
                }
            }

            await context.SaveChangesAsync();

            var homepageCount = fakeReservaties.Count(f => f.OpHomepage);
            Console.WriteLine($"  [OK] {aangemaakt} reservaties aangemaakt");
            Console.WriteLine($"  [OK] {homepageCount} recensies op homepage");
        }
    }
}
