namespace Restaurant.Models
{
    public class Tafel
    {
        [Key]
        public int Id { get; set; }
        public string? TafelNummer { get; set; }
        public int AantalPersonen { get; set; }
        public int MinAantalPersonen { get; set; }
        public bool Actief { get; set; }
        public double PositionX { get; set; }
        public double PositionY { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public string Vorm { get; set; } // "circle", "rectangle", "square"
        public string? QrBarcode { get; set; }

        public virtual ICollection<TafelLijst> TafelLijsten { get; set; } = new List<TafelLijst>();

    }
}
