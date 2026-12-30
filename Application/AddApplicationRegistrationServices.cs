using Application.Common.Behaviors;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Application
{
    public static class AddApplicationRegistrationServices
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            var applicationAssembly = typeof(AddApplicationRegistrationServices).Assembly;

            // AutoMapper
            services.AddAutoMapper(cfg =>
            {
                cfg.AddMaps(applicationAssembly);
            });

            // MediatR + ValidationBehavior
            services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssembly(applicationAssembly);
                cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
            });

            // FluentValidation
            services.AddValidatorsFromAssembly(applicationAssembly);

            // لوحة المهام: إنشاء المهام (يدوياً ومن التكرار) وربطها بالسجلات
            services.AddScoped<Application.Features.AssignedTasks.AssignedTaskCreator>();
            services.AddScoped<Application.Features.AssignedTasks.TaskLinkResolver>();

            // فرع الدراسات المركزية: أدوات المعالجات المشتركة (المستخدم الحالي، السجل، التواقيع، الإشعارات)
            services.AddScoped<Application.Features.CentralStudies.StudyKit>();

            // فرع الدراسات: الدوال المشتركة بين عمليات كل ميزة (تحميل السجل، التحويل إلى DTO…) — صنف «Support» لكل ميزة
            services.AddScoped<Application.Features.CentralStudies.ActivityLogs.StudyActivityLogSupport>();
            services.AddScoped<Application.Features.CentralStudies.Assignments.StudyAssignmentSupport>();
            services.AddScoped<Application.Features.CentralStudies.Attachments.StudyAttachmentSupport>();
            services.AddScoped<Application.Features.CentralStudies.Drawings.StudyDrawingSupport>();
            services.AddScoped<Application.Features.CentralStudies.Projects.StudyProjectSupport>();
            services.AddScoped<Application.Features.CentralStudies.Projects.StudyProjectCreator>();
            services.AddScoped<Application.Features.CentralStudies.Projects.StudyProjectReminders>();
            services.AddScoped<Application.Features.CentralStudies.Schedules.StudyScheduleSupport>();
            services.AddScoped<Application.Features.CentralStudies.Projects.StudyQualityApprovalSupport>();
            services.AddScoped<Application.Features.CentralStudies.QualityReports.StudyQualityReportSupport>();
            services.AddScoped<Application.Features.CentralStudies.Approvals.StudyApprovalDecider>();
            services.AddScoped<Application.Features.CentralStudies.Archives.StudyArchiveSupport>();
            services.AddScoped<Application.Features.CentralStudies.Drawings.StudyDrawingsZipSupport>();
            services.AddScoped<Application.Features.CentralStudies.Requests.StudyRequestSupport>();
            services.AddScoped<Application.Features.CentralStudies.Responses.StudyResponseSupport>();
            services.AddScoped<Application.Features.CentralStudies.Stages.StudyStageSupport>();
            services.AddScoped<Application.Features.CentralStudies.StartOrders.StudyStartOrderSupport>();
            services.AddScoped<Application.Features.CentralStudies.DiwanTransactions.StudyDiwanTransactionSupport>();

            // فرع الإشراف الهندسي
            services.AddScoped<Application.Features.EngineeringSupervision.SupervisionKit>();
            services.AddScoped<Application.Features.EngineeringSupervision.SupervisionStudyNotices>();
            services.AddScoped<Application.Features.EngineeringSupervision.Settings.SupervisionSettingsSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.ExecutingBranches.SupervisionExecutingBranchSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Contractors.SupervisionContractorSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Projects.SupervisionProjectSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Studies.SupervisionStudySupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Boqs.SupervisionBoqSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Contracts.SupervisionContractSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Guarantees.SupervisionGuaranteeSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Documents.SupervisionDocumentSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Documents.SupervisionGeneralDocumentSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Documents.SupervisionDocumentEffects>();
            services.AddScoped<Application.Features.EngineeringSupervision.Documents.SupervisionArchiveNotices>();
            services.AddScoped<Application.Features.EngineeringSupervision.Documents.SupervisionDocumentArchiver>();
            services.AddScoped<Application.Features.EngineeringSupervision.Approvals.SupervisionApprovalSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Visits.SupervisionVisitNotices>();
            services.AddScoped<Application.Features.EngineeringSupervision.Visits.SupervisionVisitSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Quantities.SupervisionQuantitySupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Materials.SupervisionMaterialSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.QualityReports.SupervisionQualityReportSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.PriceMatches.SupervisionPriceMatchSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Penalties.SupervisionPenaltySupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Changes.SupervisionChangeMeter>();
            services.AddScoped<Application.Features.EngineeringSupervision.Changes.SupervisionChangeEffects>();
            services.AddScoped<Application.Features.EngineeringSupervision.Changes.SupervisionChangeSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Changes.SupervisionAnnexSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Warnings.SupervisionWarningSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Acceptances.SupervisionAcceptanceSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.InvestmentHandovers.SupervisionInvestmentHandoverSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Evaluations.SupervisionEvaluationSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.FollowUp.SupervisionFollowUpSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Attachments.SupervisionAttachmentSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Tenders.SupervisionTenderSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Tenders.SupervisionTenderEffects>();
            services.AddScoped<Application.Features.EngineeringSupervision.Tenders.SupervisionTenderNotices>();
            services.AddScoped<Application.Features.EngineeringSupervision.Dashboards.SupervisionDashboardSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Dashboards.SupervisionWaitingSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Indicators.SupervisionIndicatorSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Bids.SupervisionBidSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.TenderSessions.SupervisionTenderSessionSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.TenderAwards.SupervisionTenderAwardSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Complaints.SupervisionComplaintSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.Contracts.SupervisionContractChecklistSupport>();
            services.AddScoped<Application.Features.EngineeringSupervision.SupervisionAlerts>();

            // بقية الميزات: الدوال المشتركة بين عملياتها — صنف «Support» لكل ميزة بالنمط نفسه
            services.AddScoped<Application.Features.AssignedTasks.AssignedTaskExtrasSupport>();
            services.AddScoped<Application.Features.AssignedTasks.TaskTemplatesSupport>();
            services.AddScoped<Application.Features.AssignedTasks.TaskRecurrencesSupport>();
            services.AddScoped<Application.Features.AssignedTasks.TaskLinksSupport>();
            services.AddScoped<Application.Features.DeviceInventory.Installations.InstallationSupport>();
            services.AddScoped<Application.Features.DeviceInventory.Sites.SiteSupport>();
            services.AddScoped<Application.Features.Maintenance.MaintenanceDevices.DeviceMaintenanceSupport>();
            services.AddScoped<Application.Features.Maintenance.Requests.MaintenanceRequestSupport>();
            services.AddScoped<Application.Features.Maintenance.Requests.MaintenanceRequestQuerySupport>();
            services.AddScoped<Application.Features.Maintenance.SpareParts.SparePartSupport>();
            services.AddScoped<Application.Features.Maintenance.Tasks.MaintenanceTaskSupport>();
            services.AddScoped<Application.Features.Maintenance.Transfers.MaintenanceTransferSupport>();
            services.AddScoped<Application.Features.MapLayers.Entries.MapEntrySupport>();
            services.AddScoped<Application.Features.MapLayers.Layers.MapLayerSupport>();
            services.AddScoped<Application.Features.Reports.ReportSupport>();
            services.AddScoped<Application.Features.ToDoLists.ToDoListSupport>();
            services.AddScoped<Application.Features.ToDoLists.Items.ToDoItemSupport>();
            services.AddScoped<Application.Features.Vacations.Holidays.PublicHolidaySupport>();

            return services;
        }
    }
}