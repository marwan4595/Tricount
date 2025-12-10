using AutoMapper;
using TricountApp.Models.DTO;
using TricountApp.Models.Entities;

namespace TricountApp.Models;

public class MappingProfile : Profile
{
    private readonly TricountContext _context;

    public MappingProfile(TricountContext context)
    {
        _context = context;

        // User 
        CreateMap<User, UserDto>()
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.Name));

        // Repartition 
        CreateMap<Repartition, RepartitionDto>();

        // Operation 
        CreateMap<Operation, OperationDto>()
            .ForMember(d => d.Repartitions, opt => opt.MapFrom(s => s.Repartitions));

        // Participation 
        CreateMap<Participation, UserDto>()
            .ForMember(dest => dest.Id,       opt => opt.MapFrom(src => src.User.Id))
            .ForMember(dest => dest.Email,    opt => opt.MapFrom(src => src.User.Email))
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.User.Name))
            .ForMember(dest => dest.Iban,     opt => opt.MapFrom(src => src.User.Iban))
            .ForMember(dest => dest.Role,     opt => opt.MapFrom(src => src.User.Role));

        // Tricount 
        CreateMap<Tricount, TricountDto>()
            // Participants 
            .ForMember(d => d.Participants,
                opt => opt.MapFrom(s => s.Participants))
            // Operations 
            .ForMember(d => d.Operations,
                opt => opt.MapFrom(s => s.Operations));
    }
}
