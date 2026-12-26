using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.CentralStudies;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionStudyService : ISupervisionStudyService
    {
        private readonly DataContext _context;

        public SupervisionStudyService(DataContext context) => _context = context;

        /// <summary>موعد تسليم الإصدار الحالي: V1 بتأكيد التسليم، وما بعده باكتمال نسخته</summary>
        private static IQueryable<SupervisionReadyStudyDto> Rows(IQueryable<StudyProject> query) =>
            query.AsNoTracking().Select(p => new SupervisionReadyStudyDto
            {
                StudyProjectId = p.Id,
                Code = p.Code,
                Name = p.Name,
                Version = p.Version,
                StudyBranchName = p.Request.StudyBranch.Name,
                OwnerBeneficiaryId = p.Request.MainBeneficiaryId,
                OwnerName = p.Request.MainBeneficiary,
                SubBeneficiaryId = p.Request.SubBeneficiaryId,
                SubOwnerName = p.Request.SubBeneficiary,
                GovernorateCode = p.Request.GovernorateCode,
                Area = p.Request.Area,
                CityOrVillage = p.Request.CityOrVillage,
                SiteId = p.SiteId,
                SiteName = p.Site == null ? null : p.Site.Name,
                WorkType = (int)p.Request.WorkType,
                CoordinatorName = p.Manager != null ? p.Manager.FullName : p.ExternalManagerName,
                DeliveredAt = p.Version > 1
                    ? p.Revisions.Where(r => r.Version == p.Version).Select(r => r.CompletedAt).FirstOrDefault()
                    : p.HandedOverAt ?? p.ActualEndDate
            });

        private static SupervisionReadyStudyDto Complete(SupervisionReadyStudyDto dto)
        {
            dto.GovernorateName = Governorates.NameOf(dto.GovernorateCode);
            dto.WorkTypeName = StudyRules.Name((StudyWorkType)dto.WorkType);
            return dto;
        }

        public async Task<(List<SupervisionReadyStudyDto> Items, int Total)> SearchReadyAsync(SupervisionReadyStudyFilterDto filter, int page, int pageSize)
        {
            var query = _context.StudyProjects.Where(p => p.Status == StudyProjectStatus.Completed
                && !_context.SupervisionProjects.Any(s => s.StudyProjectId == p.Id));
            if (!string.IsNullOrWhiteSpace(filter.GovernorateCode))
            {
                var code = filter.GovernorateCode.Trim();
                query = query.Where(p => p.Request.GovernorateCode == code);
            }
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(p => p.Code.Contains(text) || p.Name.Contains(text) || p.Request.MainBeneficiary.Contains(text));
            }

            var total = await query.CountAsync();
            var ids = await query.OrderByDescending(p => p.ActualEndDate).ThenByDescending(p => p.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(p => p.Id).ToListAsync();
            if (ids.Count == 0) return ([], total);
            var rows = await Rows(_context.StudyProjects.Where(p => ids.Contains(p.Id))).ToListAsync();
            return (rows.Select(Complete).OrderBy(r => ids.IndexOf(r.StudyProjectId)).ToList(), total);
        }

        public async Task<SupervisionStudyForOpening?> GetForOpeningAsync(int studyProjectId)
        {
            var study = await Rows(_context.StudyProjects.Where(p => p.Id == studyProjectId)).FirstOrDefaultAsync();
            if (study == null) return null;
            var status = await _context.StudyProjects.Where(p => p.Id == studyProjectId).Select(p => p.Status).FirstAsync();
            var openedAs = await _context.SupervisionProjects.Where(s => s.StudyProjectId == studyProjectId).Select(s => s.Code).FirstOrDefaultAsync();
            return new SupervisionStudyForOpening(Complete(study), status, openedAs);
        }

        public async Task<(SupervisionStudyPackageDto Package, DateTime? QualityReferredAt)?> GetPackageHeaderAsync(int studyProjectId)
        {
            var query = _context.StudyProjects.Where(p => p.Id == studyProjectId);
            var study = await Rows(query).FirstOrDefaultAsync();
            if (study == null) return null;
            var state = await query.Select(p => new
            {
                p.Status,
                // مؤكّد التسليم هو مؤكّد V1؛ وما بعده يكتمل بتوقيع رئيس الفرع على اعتماد الجودة
                DeliveredByName = p.Version > 1 || p.HandedOverBy == null ? null : p.HandedOverBy.FullName,
                p.QualityReferredAt
            }).FirstAsync();
            return (new SupervisionStudyPackageDto
            {
                StudyProjectId = study.StudyProjectId,
                Code = study.Code,
                Name = study.Name,
                Version = study.Version,
                Status = (int)state.Status,
                StatusName = StudyRules.Name(state.Status),
                StudyBranchName = study.StudyBranchName,
                CoordinatorName = study.CoordinatorName,
                DeliveredAt = study.DeliveredAt,
                DeliveredByName = state.DeliveredByName
            }, state.QualityReferredAt);
        }
    }
}
