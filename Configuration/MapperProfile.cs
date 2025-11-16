

using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Configuration
{
    public class MappingProfile: Profile
    {
        public MappingProfile()
        {
            CreateMap<Product, ProductViewModel>()
                .ForMember(dest => dest.CategorieNaam, opt => opt.MapFrom(src => src.Categorie.Naam))
                .ForMember(dest => dest.TypeNaam, opt => opt.MapFrom(src => src.Categorie.Type.Naam))
                .ForMember(dest => dest.HuidigePrijs, opt => opt.Ignore()); // Wordt manueel ingevuld

            CreateMap<Tijdslot, TijdslotViewModel>().ReverseMap();
            CreateMap<Tafel, TafelViewModel>().ReverseMap();
            CreateMap<Reservatie, ReservatieViewModel>().ReverseMap();

        }
    }
}
