using AutoMapper;
using Restaurant.Models;
using Restaurant.ViewModels;

namespace Restaurant.Configuration
{
    public class MapperProfile : Profile
    {
        public MapperProfile()
        {
            // ================================
            // PRODUCT MAPPINGS
            // ================================

            // Product -> ProductViewModel (klantmenu / overzichten)
            CreateMap<Product, ProductViewModel>()
                .ForMember(dest => dest.CategorieNaam, opt => opt.MapFrom(src => src.Categorie.Naam))
                .ForMember(dest => dest.TypeNaam, opt => opt.MapFrom(src => src.Categorie.Type.Naam))
                .ForMember(dest => dest.HuidigePrijs, opt => opt.Ignore()); // Wordt manueel ingevuld

            // Product <-> ProductFormViewModel (gerechten toevoegen / wijzigen)
            CreateMap<Product, ProductFormViewModel>()
                .ForMember(dest => dest.HuidigePrijs, opt => opt.Ignore())   // vullen we in controller via BerekenHuidigePrijs
                .ForMember(dest => dest.DatumVanaf, opt => opt.Ignore())     // indien nodig in controller
                .ForMember(dest => dest.CategorieId, opt => opt.MapFrom(src => src.CategorieId))
                .ForMember(dest => dest.Categorieen, opt => opt.Ignore());   // dropdown in controller

            CreateMap<ProductFormViewModel, Product>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())             // Id komt uit route/DB
                .ForMember(dest => dest.Categorie, opt => opt.Ignore())      // nav prop
                .ForMember(dest => dest.PrijsProducten, opt => opt.Ignore()); // prijzen afzonderlijk beheren

            // ================================
            // REGISTRATIE / GEBRUIKERS
            // ================================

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

            // Medewerker lijst: CustomUser -> MedewerkerListViewModel
            CreateMap<CustomUser, MedewerkerListViewModel>()
                .ForMember(dest => dest.Naam,
                           opt => opt.MapFrom(src => (src.Voornaam ?? "") + " " + (src.Achternaam ?? "")))
                .ForMember(dest => dest.Rol, opt => opt.Ignore()); // rol vullen we in controller in

            // ================================
            // TIJDSLOT
            // ================================

            CreateMap<Tijdslot, TijdslotViewModel>().ReverseMap();

            // ================================
            // RESERVATIES
            // ================================

            CreateMap<Reservatie, ReservatieViewModel>()
                .ForMember(dest => dest.Tijdsloten, opt => opt.Ignore()) // wordt niet gemapped
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Datum, opt => opt.MapFrom(src => src.Datum))
                .ForMember(dest => dest.TijdslotId, opt => opt.MapFrom(src => src.TijdSlotId))
                .ForMember(dest => dest.AantalPersonen, opt => opt.MapFrom(src => src.AantalPersonen))
                .ForMember(dest => dest.Opmerking, opt => opt.MapFrom(src => src.Opmerking));

            CreateMap<ReservatieViewModel, Reservatie>()
                .ForMember(dest => dest.Id, opt => opt.Ignore()) // Id wordt niet overschreven
                .ForMember(dest => dest.TijdSlotId, opt => opt.MapFrom(src => src.TijdslotId))
                .ForMember(dest => dest.Datum, opt => opt.MapFrom(src => src.Datum))
                .ForMember(dest => dest.AantalPersonen, opt => opt.MapFrom(src => src.AantalPersonen))
                .ForMember(dest => dest.Opmerking, opt => opt.MapFrom(src => src.Opmerking));

            // ================================
            // MAILS
            // ================================

            CreateMap<Mail, EmailViewModel>()
                .ForMember(dest => dest.body, opt => opt.MapFrom(src => src.Body ?? string.Empty));

            CreateMap<EmailViewModel, Mail>()
                .ForMember(dest => dest.Body, opt => opt.MapFrom(src => src.body))
                .ForMember(dest => dest.Id, opt => opt.Ignore());

            CreateMap<Mail, ComposeMailViewModel>()
                .ForMember(dest => dest.Onderwerp, opt => opt.MapFrom(src => src.Onderwerp ?? string.Empty))
                .ForMember(dest => dest.Body, opt => opt.MapFrom(src => src.Body ?? string.Empty));

            CreateMap<ComposeMailViewModel, Mail>()
                .ForMember(dest => dest.Id, opt => opt.Ignore());

            // ================================
            // WINKELMANDJE
            // ================================

            // Voor VoegToe(): Product → WinkelmandjeItem
            CreateMap<Product, WinkelmandjeItem>()
                    .ForMember(dest => dest.ProductId, opt => opt.MapFrom(src => src.Id))
                    .ForMember(dest => dest.ProductNaam, opt => opt.MapFrom(src => src.Naam))
                    .ForMember(dest => dest.Aantal, opt => opt.Ignore()) // Wordt later ingevuld
                    .ForMember(dest => dest.Prijs, opt => opt.Ignore())  // Wordt manueel berekend
                    .ForMember(dest => dest.Opmerking, opt => opt.Ignore());

            // Voor GetWinkelmandje(): WinkelmandjeItem → WinkelmandjeItemViewModel
            CreateMap<WinkelmandjeItem, WinkelmandjeItemViewModel>()
                .ForMember(dest => dest.Totaal, opt => opt.MapFrom(src => src.Aantal * src.Prijs));

            // ================================
            // BESTELLINGEN
            // ================================

            // Voor GetAlleBestellingen(): Bestelling → BestellingItemViewModel
            CreateMap<Bestelling, BestellingItemViewModel>()
                .ForMember(dest => dest.ProductNaam, opt => opt.MapFrom(src => src.Product.Naam))
                .ForMember(dest => dest.Prijs, opt => opt.Ignore())  // Wordt manueel berekend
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
                .ForMember(dest => dest.TafelNummer, opt => opt.MapFrom(src =>
                    src.Reservatie.Tafellijsten.Any()
                        ? string.Join(", ", src.Reservatie.Tafellijsten.Select(tl => tl.Tafel.TafelNummer))
                        : "Geen tafel"))
                .ForMember(dest => dest.StatusNaam, opt => opt.MapFrom(src => src.Status.Naam))
                .ForMember(dest => dest.StatusId, opt => opt.MapFrom(src => src.StatusId));

            // Voeg deze mapping toe aan je bestaande MappingProfile class

            CreateMap<Reservatie, EnqueteViewModel>()
                .ForMember(dest => dest.AantalSterren,
                    opt => opt.MapFrom(src => src.EvaluatieAantalSterren ?? 0))
                .ForMember(dest => dest.Opmerkingen,
                    opt => opt.MapFrom(src => src.EvaluatieOpmerkingen))
                .ForMember(dest => dest.KlantNaam,
                    opt => opt.MapFrom(src => $"{src.CustomUser.Voornaam} {src.CustomUser.Achternaam}"))
                .ForMember(dest => dest.ReservatieDatum,
                    opt => opt.MapFrom(src => src.Datum))
                .ForMember(dest => dest.TijdslotNaam,
                    opt => opt.MapFrom(src => src.Tijdslot.Naam ?? ""))
                .ForMember(dest => dest.ReservatieId,
                    opt => opt.MapFrom(src => src.Id));

            // ================================
            // CATEGORIEËN
            // ================================

            CreateMap<Categorie, CategorieFormViewModel>();

            CreateMap<CategorieFormViewModel, Categorie>()
                .ForMember(d => d.Id, opt => opt.Ignore())      // id komt uit DB / route
                .ForMember(d => d.Type, opt => opt.Ignore());

            // Ober bestellingen mapping
            CreateMap<Bestelling, OberBestellingViewModel>()
                .ForMember(dest => dest.ProductNaam, opt => opt.MapFrom(src => src.Product.Naam ?? "Onbekend"))
                .ForMember(dest => dest.StatusNaam, opt => opt.MapFrom(src => src.Status.Naam ?? "Onbekend"))
                .ForMember(dest => dest.TypeId, opt => opt.MapFrom(src => src.Product.Categorie.TypeId))
                .ForMember(dest => dest.TypeNaam, opt => opt.MapFrom(src => src.Product.Categorie.Type.Naam ?? "Onbekend"))
                .ForMember(dest => dest.TijdstipBestelling, opt => opt.MapFrom(src => src.TijdstipBestelling ?? DateTime.Now))
                .ForMember(dest => dest.ReservatieId, opt => opt.MapFrom(src => src.ReservatieId));

            // ================================
            // TAFELS
            // ================================

            // Voeg toe aan Configuration/MapperProfile.cs
            CreateMap<Reservatie, ReservatieCardViewModel>()
                .ForMember(dest => dest.KlantNaam,
                    opt => opt.MapFrom(src => $"{src.CustomUser.Voornaam} {src.CustomUser.Achternaam}"))
                .ForMember(dest => dest.TijdslotNaam,
                    opt => opt.MapFrom(src => src.Tijdslot.Naam))
                .ForMember(dest => dest.ToegewezenTafelIds,
                    opt => opt.MapFrom(src => src.Tafellijsten.Select(tl => tl.TafelId).ToList()));
            // Voeg toe
            CreateMap<Tafel, TafelItemViewModel>()
                .ForMember(dest => dest.IsGeselecteerd, opt => opt.Ignore())
                .ForMember(dest => dest.IsBeschikbaar, opt => opt.Ignore())
                .ForMember(dest => dest.Width, opt => opt.MapFrom(src => src.Width))
                .ForMember(dest => dest.Height, opt => opt.MapFrom(src => src.Height))
                .ForMember(dest => dest.Vorm, opt => opt.MapFrom(src => src.Vorm))
                .ForMember(dest => dest.PositionX, opt => opt.MapFrom(src => src.PositionX))
                .ForMember(dest => dest.PositionY, opt => opt.MapFrom(src => src.PositionY));
            
            CreateMap<Tafel, TafelBeheerViewModelV2>().ReverseMap();
                .ForMember(dest => dest.IsBeschikbaar, opt => opt.Ignore());

            // ✅ NIEUW: Reservatie -> HomepageRecensieViewModel
            CreateMap<Reservatie, HomepageRecensieViewModel>()
                .ForMember(dest => dest.KlantNaam,
                           opt => opt.MapFrom(src => $"{src.CustomUser.Voornaam} {src.CustomUser.Achternaam}"))
                .ForMember(dest => dest.AantalSterren,
                           opt => opt.MapFrom(src => src.EvaluatieAantalSterren ?? 0))
                .ForMember(dest => dest.Opmerkingen, opt => opt.MapFrom(src => src.EvaluatieOpmerkingen))
                .ForMember(dest => dest.Datum, opt => opt.MapFrom(src => src.Datum));

            // ✅ NIEUW: Reservatie -> RecensieBeheerViewModel
            CreateMap<Reservatie, RecensieBeheerViewModel>()
                .ForMember(dest => dest.ReservatieId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.KlantNaam,
                           opt => opt.MapFrom(src => $"{src.CustomUser.Voornaam} {src.CustomUser.Achternaam}"))
                .ForMember(dest => dest.Datum, opt => opt.MapFrom(src => src.Datum))
                .ForMember(dest => dest.AantalSterren,
                           opt => opt.MapFrom(src => src.EvaluatieAantalSterren ?? 0))
                .ForMember(dest => dest.Opmerkingen, opt => opt.MapFrom(src => src.EvaluatieOpmerkingen))
                .ForMember(dest => dest.ToonOpHomepage, opt => opt.MapFrom(src => src.ToonOpHomepage));
            CreateMap<Tafel, TafelBeheerViewModel>().ReverseMap();
            
            CreateMap<Reservatie, ReservatieBeheerViewModel>()
                .ForMember(dest => dest.KlantNaam, 
                    opt => opt.MapFrom(src => $"{src.CustomUser.Voornaam} {src.CustomUser.Achternaam}"))
                .ForMember(dest => dest.TijdslotId, 
                    opt => opt.MapFrom(src => src.TijdSlotId))
                .ForMember(dest => dest.Tijdsloten, 
                    opt => opt.Ignore());
            
        }
    }
}
