using Application.Common;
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
                    opt => opt.MapFrom(src => src.Branch != null ? src.Branch.Name : string.Empty))
                .ForMember(dest => dest.Kind, opt => opt.MapFrom(src => src.Kind == null ? (int?)null : (int)src.Kind.Value))
                .ForMember(dest => dest.KindName, opt => opt.MapFrom(src => DepartmentKinds.Name(src.Kind)));

            // Request DTO → Entity
            CreateMap<CreateDepartmentRequestDto, Department>();
            CreateMap<UpdateDepartmentRequestDto, Department>();
        }
    }
}
