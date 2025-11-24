namespace Restaurant.ViewModels
{
    public class ProductViewModel
    {
        public int Id { get; set; }
        public string Naam { get; set; }
        public string Beschrijving { get; set; }
        public string AllergenenInfo { get; set; }
        public string CategorieNaam { get; set; }
        public string TypeNaam { get; set; }
        public decimal HuidigePrijs { get; set; }
        public bool IsSuggestie { get; set; }
    }
}