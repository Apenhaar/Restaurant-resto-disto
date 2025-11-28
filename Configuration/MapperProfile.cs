using AutoMapper;
using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Configuration
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<Product, ProductViewModel>()
                .ForMember(dest => dest.CategorieNaam, opt => opt.MapFrom(src => src.Categorie.Naam))
                .ForMember(dest => dest.TypeNaam, opt => opt.MapFrom(src => src.Categorie.Type.Naam))
                .ForMember(dest => dest.HuidigePrijs, opt => opt.Ignore()); // Wordt manueel ingevuld

            CreateMap<RegisterViewModel, CustomUser>()
                .ForMember(dest => dest.UserName,
                           opt => opt.MapFrom(src => src.Email));

            CreateMap<MedewerkerFormViewModel, CustomUser>()
                .ForMember(dest => dest.UserName,
                           opt => opt.MapFrom(src => src.Email))
                .ForMember(dest => dest.Id,
                           opt => opt.Ignore());

            CreateMap<CustomUser, MedewerkerFormViewModel>();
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

            // Voor VoegToe(): Product → WinkelmandjeItem
            CreateMap<Product, WinkelmandjeItem>()
                .ForMember(dest => dest.ProductId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.ProductNaam, opt => opt.MapFrom(src => src.Naam))
                .ForMember(dest => dest.Aantal, opt => opt.Ignore()) // Wordt later ingevuld
                .ForMember(dest => dest.Prijs, opt => opt.Ignore()) // Wordt manueel berekend
                .ForMember(dest => dest.Opmerking, opt => opt.Ignore());

            // Voor GetWinkelmandje(): WinkelmandjeItem → WinkelmandjeItemViewModel
            CreateMap<WinkelmandjeItem, WinkelmandjeItemViewModel>()
                .ForMember(dest => dest.Totaal, opt => opt.MapFrom(src => src.Aantal * src.Prijs));

            // Voor GetAlleBestellingen(): Bestelling → BestellingItemViewModel
            CreateMap<Bestelling, BestellingItemViewModel>()
                .ForMember(dest => dest.ProductNaam, opt => opt.MapFrom(src => src.Product.Naam))
                .ForMember(dest => dest.Prijs, opt => opt.Ignore()) // Wordt manueel berekend
                .ForMember(dest => dest.Totaal, opt => opt.Ignore()); // Wordt manueel berekend

            // Voor MijnBestellingen(): Bestelling → BestellingOverzichtViewModel
            CreateMap<Bestelling, BestellingOverzichtViewModel>()
                .ForMember(dest => dest.ProductNaam, opt => opt.MapFrom(src => src.Product.Naam))
                .ForMember(dest => dest.CategorieNaam, opt => opt.MapFrom(src => src.Product.Categorie.Naam))
                .ForMember(dest => dest.TypeNaam, opt => opt.MapFrom(src => src.Product.Categorie.Type.Naam))
                .ForMember(dest => dest.StatusNaam, opt => opt.MapFrom(src => src.Status.Naam))
                .ForMember(dest => dest.TijdstipBestelling, opt => opt.MapFrom(src => src.TijdstipBestelling ?? DateTime.Now))
                .ForMember(dest => dest.Prijs, opt => opt.Ignore()); // Wordt manueel berekend

            // Voor KokBestellingen: Bestelling → KokBestellingViewModel
            CreateMap<Bestelling, KokBestellingViewModel>()
                .ForMember(dest => dest.ProductNaam, opt => opt.MapFrom(src => src.Product.Naam ?? "Onbekend"))
                .ForMember(dest => dest.TijdstipBestelling, opt => opt.MapFrom(src => src.TijdstipBestelling ?? DateTime.Now))
                .ForMember(dest => dest.TafelNummer, opt => opt.MapFrom(src => "TBD"))
                .ForMember(dest => dest.StatusNaam, opt => opt.MapFrom(src => src.Status.Naam))
                .ForMember(dest => dest.StatusId, opt => opt.MapFrom(src => src.StatusId));
        }
    }
}