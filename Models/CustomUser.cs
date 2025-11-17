using Microsoft.AspNetCore.Identity;

namespace Restaurant.Models
{
    public class CustomUser : IdentityUser
    {
        public string Voornaam { get; set; } = "NA";
        public string Achternaam { get; set; } = "NA";
        public string? Adres { get; set; }
        public string? Huisnummer { get; set; }
        public string? Postcode { get; set; }
        public string? Gemeente { get; set; }
        public bool Actief { get; set; }

        public int LandId { get; set; }

        public virtual Land Land { get; set; }
        public virtual ICollection<Reservatie> Reservaties { get; set; } = new List<Reservatie>();
    }
}