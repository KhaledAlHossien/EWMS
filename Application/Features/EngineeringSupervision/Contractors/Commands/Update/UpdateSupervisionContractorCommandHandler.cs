using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Contractors.Commands.Update
{
    public class UpdateSupervisionContractorCommandHandler : IRequestHandler<UpdateSupervisionContractorCommand, SupervisionContractorDto>
    {
        private readonly ISupervisionContractorService _service;
        private readonly SupervisionContractorSupport _support;
        private readonly SupervisionKit _kit;

        public UpdateSupervisionContractorCommandHandler(ISupervisionContractorService service, SupervisionContractorSupport support, SupervisionKit kit)
        {
            _service = service;
            _support = support;
            _kit = kit;
        }

        public async Task<SupervisionContractorDto> Handle(UpdateSupervisionContractorCommand request, CancellationToken ct)
        {
            var viewer = await _kit.ViewerAsync();
            var entity = await _support.LoadAsync(request.Id);
            await _support.EnsureUniqueAsync(request.Dto, entity.Id);

            var before = Snapshot(entity);
            SupervisionContractorSupport.Apply(request.Dto, entity);
            var changes = Compare(before, Snapshot(entity));
            entity.UpdatedAt = DateTime.Now;
            await _service.UpdateAsync(entity, request.Dto.RowVersion);
            if (changes.Any)
                await _kit.LogAsync(viewer.User.BranchId, null, SupervisionEntityType.Contractor, entity.Id, SupervisionLogAction.Edited,
                    $"عدّل بيانات {entity.Name}", changes.Text);
            return await _support.DetailAsync(entity.Id, viewer);
        }

        private static List<(string Label, string? Value)> Snapshot(SupervisionContractor c) =>
        [
            ("النوع", SupervisionRules.Name(c.Kind)), ("الاسم", c.Name), ("الشركة", c.CompanyName), ("الرقم الوطني", c.NationalId),
            ("الهاتف", c.Phone), ("العنوان", c.Address), ("الاختصاص", c.Specialty), ("السجل التجاري", c.CommercialRegister),
            ("انتهاء السجل", c.CommercialRegisterExpiry?.ToString("yyyy/MM/dd")), ("عضوية النقابة", c.UnionMembership),
            ("انتهاء العضوية", c.UnionMembershipExpiry?.ToString("yyyy/MM/dd")),
            ("الملاءة المالية ($)", SupervisionChanges.Number(c.FinancialCapacityUsd)), ("الملاحظات", c.Notes)
        ];

        private static SupervisionChanges Compare(List<(string Label, string? Value)> before, List<(string Label, string? Value)> after)
        {
            var changes = new SupervisionChanges();
            for (var i = 0; i < before.Count; i++) changes.Add(before[i].Label, before[i].Value, after[i].Value);
            return changes;
        }
    }
}
