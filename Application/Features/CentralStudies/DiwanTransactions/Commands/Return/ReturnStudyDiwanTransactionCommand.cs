using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using MediatR;

namespace Application.Features.CentralStudies.DiwanTransactions.Commands.Return
{
    /// <summary>رئيس الفرع يعيد المعاملة إلى الديوان لتصحيحها أو تصحيح مرفقاتها (السبب إلزامي)</summary>
    public record ReturnStudyDiwanTransactionCommand(int Id, StudyDiwanReturnFormDto Dto) : IRequest<StudyDiwanTransactionDto>;
}
