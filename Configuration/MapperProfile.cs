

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

            // Reservatie mapping
            CreateMap<Reservatie, ReservatieViewModel>()
                .ForMember(dest => dest.Tijdsloten, opt => opt.Ignore()) // wordt niet gemapped
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Datum, opt => opt.MapFrom(src => src.Datum))
                .ForMember(dest => dest.TijdslotId, opt => opt.MapFrom(src => src.TijdSlotId))
                .ForMember(dest => dest.AantalPersonen, opt => opt.MapFrom(src => src.AantalPersonen))
                .ForMember(dest => dest.Opmerking, opt => opt.MapFrom(src => src.Opmerking));

            // Reverse mapping: VM -> entity
            CreateMap<ReservatieViewModel, Reservatie>()
                .ForMember(dest => dest.Id, opt => opt.Ignore()) // Id wordt niet overschreven
                .ForMember(dest => dest.TijdSlotId, opt => opt.MapFrom(src => src.TijdslotId))
                .ForMember(dest => dest.Datum, opt => opt.MapFrom(src => src.Datum))
                .ForMember(dest => dest.AantalPersonen, opt => opt.MapFrom(src => src.AantalPersonen))
                .ForMember(dest => dest.Opmerking, opt => opt.MapFrom(src => src.Opmerking));

        }
    }
}
