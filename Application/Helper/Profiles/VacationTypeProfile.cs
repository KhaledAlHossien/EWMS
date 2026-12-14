using Application.DTOs.Response.Vacations;
using Application.Features.VacationTypes.Commands.Create;
using Application.Features.VacationTypes.Commands.Update;
using AutoMapper;
using Domain.Entities.Vacations;

namespace Application.Helper.Profiles
{
    public class VacationTypeProfile : Profile
    {
        public VacationTypeProfile()
        {
            CreateMap<VacationType, VacationTypeResponseDto>();
            CreateMap<CreateVacationTypeCommand, VacationType>();
            CreateMap<UpdateVacationTypeCommand, VacationType>();
        }
    }
}
