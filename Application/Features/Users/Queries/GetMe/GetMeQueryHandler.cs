using Application.DTOs.Response.Identity;
using Application.Interfaces.Identity;
using AutoMapper;
using MediatR;

namespace Application.Features.Users.Queries.GetMe
{
    public class GetMeQueryHandler : IRequestHandler<GetMeQuery, UserResponseDto>
    {
        private readonly IUserService _userService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IUserSignatureService _signatures;
        private readonly IMapper _mapper;

        public GetMeQueryHandler(
            IUserService userService,
            ICurrentUserService currentUserService,
            IUserSignatureService signatures,
            IMapper mapper)
        {
            _userService = userService;
            _currentUserService = currentUserService;
            _signatures = signatures;
            _mapper = mapper;
        }

        public async Task<UserResponseDto> Handle(GetMeQuery request, CancellationToken cancellationToken)
        {
            var user = await _userService.GetWithDetailsAsync(_currentUserService.UserId)
                ?? throw new KeyNotFoundException("المستخدم غير موجود");

            var dto = _mapper.Map<UserResponseDto>(user);
            dto.HasSignature = await _signatures.GetCurrentIdAsync(user.Id) != null;
            return dto;
        }
    }
}
