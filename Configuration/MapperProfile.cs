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
        }
    }
}