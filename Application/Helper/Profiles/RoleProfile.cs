using Application.DTOs.Response.Identity;
using AutoMapper;
using Domain.Entities.Identity;

namespace Application.Helper.Profiles
{
    public class RoleProfile : Profile
    {
        public RoleProfile()
        {
            CreateMap<Role, RoleResponseDto>()
                .ForMember(dest => dest.Permissions, opt => opt.Ignore());

            CreateMap<Permission, PermissionResponseDto>();
        }
    }
}
