using Application.DTOs.Response.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contracts.Queries.GetChecklist
{
    public class GetSupervisionContractChecklistQueryHandler : IRequestHandler<GetSupervisionContractChecklistQuery, SupervisionContractChecklistResultDto>
    {
        private readonly SupervisionContractSupport _support;
        private readonly SupervisionContractChecklistSupport _checklist;
        private readonly SupervisionKit _kit;

        public GetSupervisionContractChecklistQueryHandler(SupervisionContractSupport support, SupervisionContractChecklistSupport checklist, SupervisionKit kit)
        {
            _support = support;
            _checklist = checklist;
            _kit = kit;
        }

        public async Task<SupervisionContractChecklistResultDto> Handle(GetSupervisionContractChecklistQuery request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            return await _checklist.DetailAsync(await _support.LoadAsync(request.Id, viewer), viewer);
        }
    }
}
