namespace Restaurant.ViewModels
{
    public class KokBestellingenOverzichtViewModel
    {
        public List<KokBestellingGroepViewModel> ActieveGroepen { get; set; } = new();
        public List<KokBestellingGroepViewModel> KlareGroepen { get; set; } = new();
    }
}