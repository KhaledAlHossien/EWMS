using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Projects;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Boqs
{
    /// <summary>ما تتشاركه عمليات جدول الكميات: التحميل بالحدّ، إضافة نسخة (من ملف أو إدخال)، وإخفاء الأسعار التقديرية</summary>
    public class SupervisionBoqSupport
    {
        private readonly ISupervisionBoqService _service;
        private readonly ISupervisionContractService _contracts;
        private readonly SupervisionProjectSupport _projects;
        private readonly SupervisionKit _kit;

        public SupervisionBoqSupport(ISupervisionBoqService service, ISupervisionContractService contracts, SupervisionProjectSupport projects, SupervisionKit kit)
        {
            _service = service;
            _contracts = contracts;
            _projects = projects;
            _kit = kit;
        }

        public async Task<SupervisionBoq> LoadAsync(int id, Viewer viewer)
        {
            var boq = await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("جدول الكميات غير موجود");
            SupervisionRules.EnsureInScope(viewer, boq.Project.BranchId);
            return boq;
        }

        /// <summary>المشروع الذي تُضاف إليه نسخة: ضمن الحدّ ومفتوح</summary>
        public async Task<SupervisionProject> OpenProjectAsync(int projectId, Viewer viewer)
        {
            var project = await _projects.LoadAsync(projectId, viewer);
            SupervisionRules.EnsureOpen(project);
            return project;
        }

        /// <summary>النسخة الجديدة تصير هي المعمول بها، والعقود القائمة تبقى على نسخها</summary>
        public async Task<SupervisionBoq> AddVersionAsync(SupervisionProject project, Viewer viewer, SupervisionCurrency currency, string? fileName,
            IEnumerable<SupervisionBoqItemFormDto> items)
        {
            var boq = new SupervisionBoq
            {
                ProjectId = project.Id,
                Currency = currency,
                SourceFileName = fileName,
                ImportedByUserId = viewer.Id,
                ImportedAt = DateTime.Now,
                Items = items.Select((i, index) => new SupervisionBoqItem
                {
                    SortOrder = index + 1,
                    Code = i.Code!.Trim(),
                    Section = SupervisionRules.Clean(i.Section),
                    Description = i.Description!.Trim(),
                    Unit = i.Unit!.Trim(),
                    Quantity = i.Quantity,
                    EstimatedUnitPrice = i.EstimatedUnitPrice
                }).ToList()
            };
            await _service.AddVersionAsync(boq);
            await _kit.LogAsync(project, SupervisionEntityType.Boq, boq.Id,
                fileName == null ? SupervisionLogAction.Created : SupervisionLogAction.Imported,
                $"أضاف النسخة V{boq.VersionNumber} من جدول الكميات",
                $"عدد البنود: {boq.Items.Count}{(fileName == null ? " (إدخال يدوي)" : $" — من الملف «{fileName}»")}");
            return boq;
        }

        /// <summary>اسم العملة والأعلام، والأسعار التقديرية لمن يملك صلاحية رؤيتها فقط</summary>
        public static SupervisionBoqDto Complete(SupervisionBoqDto dto, SupervisionProject project, Viewer viewer)
        {
            dto.CurrencyName = SupervisionRules.Name((SupervisionCurrency)dto.Currency);
            dto.CanDelete = !dto.InUse && SupervisionRules.IsOpen(project.Status)
                && SupervisionRules.Can(viewer, SupervisionPermissions.DeleteBoq, project.BranchId);
            dto.PricesHidden = !CanSeePrices(viewer, project);
            if (dto.PricesHidden) dto.EstimatedTotal = null;
            foreach (var item in dto.Items)
            {
                if (dto.PricesHidden) item.EstimatedUnitPrice = null;
                item.EstimatedTotal = item.EstimatedUnitPrice is decimal price ? SupervisionRules.LineTotal(item.Quantity, price) : null;
            }
            return dto;
        }

        public static bool CanSeePrices(Viewer viewer, SupervisionProject project) =>
            SupervisionRules.Can(viewer, SupervisionPermissions.ViewEstimatedPrices, project.BranchId);

        /// <summary>النسخة ببنودها وما تعاقدت عليه العقود من كل بند</summary>
        public async Task<SupervisionBoqDto> DetailAsync(SupervisionBoq boq, Viewer viewer)
        {
            var dto = await _service.GetDtoAsync(boq.Id) ?? throw new KeyNotFoundException("جدول الكميات غير موجود");
            var contracted = SupervisionBoqRules.Contracted(boq.Id, dto.Items.Select(i => (i.Id, i.Code)).ToList(),
                await _contracts.GetContractedAsync(boq.ProjectId));
            foreach (var item in dto.Items) item.ContractedQuantity = contracted[item.Id];
            return Complete(dto, boq.Project, viewer);
        }
    }
}
