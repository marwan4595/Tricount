using AutoMapper;
using TricountApp.Models.Entities;

namespace TricountApp.Models;

/*
Cette classe sert à configurer AutoMapper pour lui indiquer quels sont les mappings possibles
et, le cas échéant, paramétrer ces mappings de manière déclarative (nous verrons des exemples plus tard).
*/
public class MappingProfile : Profile
{
    private readonly TricountContext _context;

    /*
    Le gestionnaire de dépendance injecte une instance du contexte EF dont le mapper peut
    se servir en cas de besoin (ce n'est pas encore le cas).
    */
    public MappingProfile(TricountContext context)
    {
        _context = context;

        CreateMap<User, UserDto>()
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.Name));

        CreateMap<Repartition, RepartitionDto>();

        CreateMap<Operation, OperationDto>();

        // pas besoin de participationDto car au final c'est juste les info UserDto
        CreateMap<Participation, UserDto>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => src.User.Id))
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.User.Email))
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.User.Name))
            .ForMember(dest => dest.Iban, opt => opt.MapFrom(src => src.User.Iban))
            .ForMember(dest => dest.Role, opt => opt.MapFrom(src => src.User.Role));

        CreateMap<Tricount, TricountDto>();
    }
}
