namespace Restaurant.ViewModels
{
    public class MenuViewModel
    {
        public List<ProductViewModel> EtenProducten { get; set; } = new();
        public List<ProductViewModel> DrinkenProducten { get; set; } = new();
    }
}