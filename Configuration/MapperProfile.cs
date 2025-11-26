using AutoMapper;
using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Configuration
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Product -> ProductViewModel
            CreateMap<Product, ProductViewModel>()
                .ForMember(dest => dest.CategorieNaam, opt => opt.MapFrom(src => src.Categorie.Naam))
                .ForMember(dest => dest.TypeNaam, opt => opt.MapFrom(src => src.Categorie.Type.Naam))
                .ForMember(dest => dest.HuidigePrijs, opt => opt.Ignore()); // Wordt manueel ingevuld

            // Registratie
            CreateMap<RegisterViewModel, CustomUser>()
                .ForMember(dest => dest.UserName,
                           opt => opt.MapFrom(src => src.Email));

            // Medewerker form: VM -> CustomUser
            CreateMap<MedewerkerFormViewModel, CustomUser>()
                .ForMember(dest => dest.UserName,
                           opt => opt.MapFrom(src => src.Email))
                .ForMember(dest => dest.Id,
                           opt => opt.Ignore());

            // Medewerker form: CustomUser -> VM
            CreateMap<CustomUser, MedewerkerFormViewModel>();

            // ✅ Medewerker lijst: CustomUser -> MedewerkerListViewModel
            CreateMap<CustomUser, MedewerkerListViewModel>()
                .ForMember(dest => dest.Naam,
                           opt => opt.MapFrom(src => (src.Voornaam ?? "") + " " + (src.Achternaam ?? "")))
                .ForMember(dest => dest.Rol, opt => opt.Ignore()); // rol vullen we in controller in

            // Tijdslot
            CreateMap<Tijdslot, TijdslotViewModel>().ReverseMap();

            // Reservatie mapping
            CreateMap<Reservatie, ReservatieViewModel>()
                .ForMember(dest => dest.Tijdsloten, opt => opt.Ignore()) // wordt niet gemapped
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Datum, opt => opt.MapFrom(src => src.Datum))
                .ForMember(dest => dest.TijdslotId, opt => opt.MapFrom(src => src.TijdSlotId))
                .ForMember(dest => dest.AantalPersonen, opt => opt.MapFrom(src => src.AantalPersonen))
                .ForMember(dest => dest.Opmerking, opt => opt.MapFrom(src => src.Opmerking));

            // Reservatie: VM -> entity
            CreateMap<ReservatieViewModel, Reservatie>()
                .ForMember(dest => dest.Id, opt => opt.Ignore()) // Id wordt niet overschreven
                .ForMember(dest => dest.TijdSlotId, opt => opt.MapFrom(src => src.TijdslotId))
                .ForMember(dest => dest.Datum, opt => opt.MapFrom(src => src.Datum))
                .ForMember(dest => dest.AantalPersonen, opt => opt.MapFrom(src => src.AantalPersonen))
                .ForMember(dest => dest.Opmerking, opt => opt.MapFrom(src => src.Opmerking));

            // Categorie -> CategorieFormViewModel
            CreateMap<Categorie, CategorieFormViewModel>();

            // CategorieFormViewModel -> Categorie
            CreateMap<CategorieFormViewModel, Categorie>()
                .ForMember(d => d.Id, opt => opt.Ignore())      // id komt uit DB / route
                .ForMember(d => d.Type, opt => opt.Ignore());
        }
    }
}