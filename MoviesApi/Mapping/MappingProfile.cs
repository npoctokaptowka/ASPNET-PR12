using AutoMapper;
using MoviesApi.DTOs;
using MoviesApi.Models;

namespace MoviesApi.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<AppUser, UserDTO>();
        CreateMap<Movie, MovieDTO>();
        CreateMap<Movie, MovieSummaryDTO>();
        CreateMap<Rental, RentalSummaryDTO>();
        CreateMap<Rental, RentalDTO>();

        CreateMap<CreateMovieDTO, Movie>(MemberList.Source);
        CreateMap<UpdateMovieDTO, Movie>(MemberList.Source);
        var patch = CreateMap<PatchMovieDTO, Movie>(MemberList.Source);
        patch.ForMember(m => m.Rating, member => member.PreCondition(dto => dto.Rating.HasValue));
        patch.ForMember(m => m.Duration, member => member.PreCondition(dto => dto.Duration.HasValue));
        patch.ForMember(m => m.ReleaseYear, member => member.PreCondition(dto => dto.ReleaseYear.HasValue));
        patch.ForAllMembers(member =>
            member.Condition((source, destination, value) => value is not null));
        CreateMap<CreateRentalDTO, Rental>(MemberList.Source);
        CreateMap<UpdateRentalDTO, Rental>(MemberList.Source);
        CreateMap<PatchRentalDTO, Rental>(MemberList.Source).ForAllMembers(
            member => member.Condition((source, destination, value) => value is not null));
    }
}
