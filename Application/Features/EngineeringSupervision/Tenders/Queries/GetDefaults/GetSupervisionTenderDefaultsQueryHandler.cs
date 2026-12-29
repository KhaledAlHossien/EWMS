using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Projects;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using MediatR;

namespace Application.Features.EngineeringSupervision.Tenders.Queries.GetDefaults
{
    public class GetSupervisionTenderDefaultsQueryHandler : IRequestHandler<GetSupervisionTenderDefaultsQuery, SupervisionTenderDefaultsDto>
    {
        private readonly SupervisionProjectSupport _projects;
        private readonly SupervisionKit _kit;

        public GetSupervisionTenderDefaultsQueryHandler(SupervisionProjectSupport projects, SupervisionKit kit)
        {
            _projects = projects;
            _kit = kit;
        }

        public async Task<SupervisionTenderDefaultsDto> Handle(GetSupervisionTenderDefaultsQuery request, CancellationToken ct)
        {
            var project = await _projects.LoadAsync(request.ProjectId, await _kit.ViewerAsync());
            var settings = await _kit.SettingsAsync(project.BranchId);
            var path = (SupervisionTenderPath)request.Path;
            var technical = SupervisionTenderRules.HasTechnical(path);
            var terms = new SupervisionTermsDto();
            SupervisionRules.CopyTerms(settings, terms);
            return new SupervisionTenderDefaultsDto
            {
                OfferValidityDays = settings.OfferValidityDays,
                DocsPassScore = SupervisionTenderRules.HasDocuments(path) ? settings.DocsPassScore : 0,
                TechnicalPassScore = technical ? settings.TechnicalPassScore : null,
                TechnicalWeightPercent = technical ? settings.TechnicalWeightPercent : null,
                MinAnnouncementDays = SupervisionTenderRules.HasDocuments(path) ? settings.MinAnnouncementDays : 0,
                Terms = terms,
                Criteria = SupervisionTenderRules.DefaultCriteria(path).Select(ToDto).ToList(),
                OptionalCriteria = SupervisionTenderRules.HasDocuments(path) ? [ToDto(SupervisionTenderRules.MachineryCriterion())] : []
            };
        }

        private static SupervisionTenderCriterionDto ToDto(SupervisionTenderCriterion criterion) => new()
        {
            Phase = (int)criterion.Phase,
            PhaseName = SupervisionRules.Name(criterion.Phase),
            Title = criterion.Title,
            MaxScore = criterion.MaxScore,
            IsMandatory = criterion.IsMandatory
        };
    }
}
