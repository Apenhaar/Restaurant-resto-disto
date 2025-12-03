namespace Restaurant.ViewModels
{
    public class OberBestellingenOverzichtViewModel
    {
        public List<OberBestellingGroepViewModel> ActieveGroepen { get; set; } = new();
        public List<OberBestellingGroepViewModel> GeleverdeGroepen { get; set; } = new();
    }
}