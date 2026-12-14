using Application.DTOs.Request.Common;
using Application.DTOs.Request.Vacations;
using Application.DTOs.Response.Vacations;
using MediatR;

namespace Application.Features.Vacations.Commands.Create
{
    // النتيجة قائمة بعنصر واحد: بقي شكلها كما كان (كان الطلب يُقسَّم مدفوع/غير مدفوع عند التقديم قبل 2026-10-04)
    public class CreateVacationCommand : IRequest<List<VacationResponseDto>>
    {
        public CreateVacationRequestDto VacationDto { get; set; }
        public int UserId { get; set; }
        public List<UploadedFileDto> Attachments { get; set; }

        public CreateVacationCommand(CreateVacationRequestDto dto, int userId, List<UploadedFileDto>? attachments = null)
        {
            VacationDto = dto;
            UserId = userId;
            Attachments = attachments ?? new();
        }
    }
}
