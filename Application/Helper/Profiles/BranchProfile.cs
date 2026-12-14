using Application.DTOs.Request.Organization;
using Application.DTOs.Response.Organization;
using AutoMapper;
using Domain.Entities.Organization;

namespace Application.Helper.Profiles
{
    public class BranchProfile : Profile
    {
        public BranchProfile()
        {
            CreateMap<CreateBranchRequestDto, Branch>();
            CreateMap<UpdateBranchRequestDto, Branch>();
            CreateMap<Branch, BranchResponseDto>();
        }
    }
}
