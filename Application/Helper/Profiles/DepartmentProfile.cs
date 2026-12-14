using Application.DTOs.Request.Organization;
using Application.DTOs.Response.Organization;
using AutoMapper;
using Domain.Entities.Organization;

namespace Application.Helper.Profiles
{
    public class DepartmentProfile : Profile
    {
        public DepartmentProfile()
        {
            // Entity → Response DTO
            CreateMap<Department, DepartmentResponseDto>()
                .ForMember(dest => dest.BranchName,
                    opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : string.Empty));

            // Request DTO → Entity
            CreateMap<CreateDepartmentRequestDto, Department>();
            CreateMap<UpdateDepartmentRequestDto, Department>();
        }
    }
}
