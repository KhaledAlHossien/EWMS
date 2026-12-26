using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Boqs.Queries.GetTemplate
{
    public class GetSupervisionItemsTemplateQueryHandler : IRequestHandler<GetSupervisionItemsTemplateQuery, SupervisionFileDto>
    {
        private readonly ISupervisionItemsSpreadsheet _spreadsheet;

        public GetSupervisionItemsTemplateQueryHandler(ISupervisionItemsSpreadsheet spreadsheet) => _spreadsheet = spreadsheet;

        public Task<SupervisionFileDto> Handle(GetSupervisionItemsTemplateQuery request, CancellationToken ct) =>
            Task.FromResult(SupervisionFileDto.Excel("supervision-items-template.xlsx", _spreadsheet.Template()));
    }
}
