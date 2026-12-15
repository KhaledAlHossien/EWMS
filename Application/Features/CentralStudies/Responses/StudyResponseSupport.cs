using Application.Common;
using Application.DTOs.Request.CentralStudies;
using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Identity;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Responses
{
    /// <summary>الدوال المشتركة بين عمليات Responses (تحميل السجل، التحويل إلى DTO، الأعلام…) — منقولة من المعالج الواحد القديم</summary>
    public class StudyResponseSupport
    {
        private readonly IStudyResponseService _service;
        private readonly IUserService _users;
        private readonly IStudyApprovalService _approvals;
        private readonly StudyKit _kit;

        public StudyResponseSupport(IStudyResponseService service, IUserService users, IStudyApprovalService approvals, StudyKit kit)
        {
            _service = service;
            _users = users;
            _approvals = approvals;
            _kit = kit;
        }

        public StudyResponseDto ToDto(StudyAssignmentResponse e, Viewer viewer)
        {
            var dto = _kit.Mapper.Map<StudyResponseDto>(e);
            var inScope = StudyRules.InScope(viewer, e.Assignment.Request.BranchId);
            dto.CanEditFollowingPart = CanEditFollowing(viewer, e);
            dto.CanEditPlanningPart = false;   // يُحسب في التفاصيل (يحتاج سطور التواقيع)
            dto.CanEditPlanningOfficeDays = false;
            dto.FollowingPartMissing = StudyResponseParts.FollowingMissing(e);
            dto.PlanningPartMissing = StudyResponseParts.PlanningMissing(e);
            dto.CanEdit = dto.CanEditFollowingPart;
            dto.CanSubmit = dto.CanEditFollowingPart;
            dto.CanDelete = inScope && viewer.Has("DeleteStudyResponse") && e.Status == StudyDocumentStatus.Draft
                            && StudyRules.InDepartment(viewer, e.Assignment.FollowingDepartmentId);
            var diwanOpen = e.DiwanTransaction is { } diwan && diwan.Status != StudyDocumentStatus.Cancelled;
            dto.CanCancel = inScope && viewer.Has(StudyPermissions.CancelDocuments)
                            && e.Status is not (StudyDocumentStatus.Draft or StudyDocumentStatus.Cancelled)
                            && (e.StartOrder == null || e.StartOrder.Status == StudyDocumentStatus.Cancelled) && !diwanOpen;
            dto.CanDelete = dto.CanDelete && e.DiwanTransaction == null;
            dto.CanCreateDiwanTransaction = inScope && viewer.Has(StudyPermissions.CreateDiwan) && e.Status == StudyDocumentStatus.Approved
                                            && e.DiwanTransaction == null && e.StartOrder == null;
            return dto;
        }

        public async Task ValidateAsync(StudyResponseFormDto dto, int branchId)
        {
            if (dto.ProposedManagerUserId is int managerId)
                StudyRules.EnsureBranchEmployee(await _users.GetByIdAsync(managerId), branchId, "منسق المشروع المقترح");
        }

        public static void EnsureFollowingDepartment(Viewer viewer, StudyAssignmentResponse entity)
        {
            if (!StudyRules.InDepartment(viewer, entity.Assignment.FollowingDepartmentId))
                throw new UnauthorizedAccessException("يعدّل الرد موظفو القسم المتابع للتكليف");
        }

        /// <summary>جزء القسم المتابع: مسودة أو مرفوض، لموظفي قسم التكليف المتابع (مدير النظام بلا حدّ)</summary>
        public static bool CanEditFollowing(Viewer viewer, StudyAssignmentResponse e) =>
            StudyRules.InScope(viewer, e.Assignment.Request.BranchId) && viewer.Has("EditStudyResponse")
            && StudyRules.IsEditable(e.Status) && StudyRules.InDepartment(viewer, e.Assignment.FollowingDepartmentId);

        /// <summary>جزء التخطيط: الرد بانتظار الاعتماد، وقع القسم المتابع ولم يوقّع التخطيط بعد</summary>
        public static bool CanEditPlanning(Viewer viewer, StudyAssignmentResponse e, IReadOnlyCollection<StudyApproval> rows) =>
            viewer.Has(StudyPermissions.EditResponsePlanning) && IsPlanningTurn(viewer, e, rows);

        /// <summary>مدة مكتب التخطيط: النافذة نفسها، بصلاحيتها المنفصلة</summary>
        public static bool CanEditPlanningOfficeDays(Viewer viewer, StudyAssignmentResponse e, IReadOnlyCollection<StudyApproval> rows) =>
            viewer.Has(StudyPermissions.SetPlanningOfficeDays) && IsPlanningTurn(viewer, e, rows);

        /// <summary>دور التخطيط: في الفرع، والرد بانتظار الاعتماد، وقّع القسم المتابع ولم يوقّع التخطيط بعد</summary>
        private static bool IsPlanningTurn(Viewer viewer, StudyAssignmentResponse e, IReadOnlyCollection<StudyApproval> rows)
        {
            if (!StudyRules.InScope(viewer, e.Assignment.Request.BranchId) || e.Status != StudyDocumentStatus.PendingApproval) return false;
            var planning = rows.FirstOrDefault(r => r.SignerRole == StudySignerRole.PlanningAndProjects);
            var following = rows.FirstOrDefault(r => r.SignerRole == StudySignerRole.FollowingDepartment);
            return planning is { Decision: StudyDecision.Pending } && following != null && StudyRules.IsPositive(following.Decision);
        }

        public async Task<StudyAssignmentResponse> LoadAsync(int id, Viewer viewer)
        {
            var entity = await _service.GetByIdAsync(id) ?? throw new KeyNotFoundException("إشعار الرد غير موجود");
            StudyRules.EnsureInScope(viewer, entity.Assignment.Request.BranchId);
            return entity;
        }

        public async Task<StudyResponseDto> DetailAsync(int id, Viewer viewer)
        {
            var entity = await LoadAsync(id, viewer);
            var dto = ToDto(entity, viewer);
            dto.Chain = await _kit.ChainAsync(entity.Assignment.RequestId);
            dto.Approvals = await _kit.ApprovalsAsync(ApprovalOwner.Of(entity));
            foreach (var row in dto.Approvals.Where(a => a.CanDecide))
                row.BlockedReason = StudyResponseParts.BlockedApproval(entity, (StudySignerRole)row.SignerRole);
            await _kit.AddWhoIsNextAsync(dto, StudyEntityType.Response, entity.Id, ApprovalOwner.Of(entity));
            var rows = await _approvals.GetForOwnerAsync(StudyEntityType.Response, entity.Id);
            dto.CanEditPlanningPart = CanEditPlanning(viewer, entity, rows);
            dto.CanEditPlanningOfficeDays = CanEditPlanningOfficeDays(viewer, entity, rows);
            dto.CanEdit = dto.CanEditFollowingPart || dto.CanEditPlanningPart;
            return dto;
        }

        /// <summary>جزء القسم المتابع: الحقول البسيطة + المباني بنوعها (مفتاحها مركّب) وبنود التكلفة تُستبدل</summary>
        public static void Apply(StudyResponseFormDto dto, StudyAssignmentResponse e)
        {
            var costsInUsd = e.CostsInUsd || dto.CostsInUsd;
            if (!costsInUsd && dto.UsdToSypRate != null)
                throw new InvalidOperationException("سعر الصرف يُستخدم فقط عند التسعير بالدولار");

            if (StudyResponseBuildings.Problem(dto) is { } shape)
                throw new InvalidOperationException(shape);

            // المساحة كاملة لكل نوع: مجموع (مساحة المبنى × تكراره)
            var areas = dto.Buildings.ToDictionary(b => b.BuildingType, b => b.Details.Sum(d => d.Area * d.Repetitions));
            if (areas.Values.Any(a => a > StudyResponseFormValidator.MaxBuildingArea))
                throw new InvalidOperationException("المساحة الإجمالية للمباني خارج النطاق");

            e.ResponseDate = dto.ResponseDate.Date;
            // موظف أو اسم من خارج النظام (المحقّق يرفض الاثنين معاً)
            e.ProposedManagerUserId = dto.ProposedManagerUserId;
            e.ProposedExternalManagerName = dto.ProposedManagerUserId == null ? StudyRules.Clean(dto.ProposedExternalManagerName) : null;
            e.Recommendation = (StudyRecommendation)dto.Recommendation;
            e.SiteArea = dto.SiteArea;
            e.SiteNote = StudyRules.Clean(dto.SiteNote);
            e.InitialCost = dto.InitialCost;
            e.CostsInUsd = costsInUsd;
            e.UsdToSypRate = dto.UsdToSypRate;

            var buildingTypes = dto.Buildings.Select(b => (StudyBuildingType)b.BuildingType).ToHashSet();
            e.Buildings.RemoveAll(b => !buildingTypes.Contains(b.BuildingType));
            foreach (var b in dto.Buildings)
            {
                var type = (StudyBuildingType)b.BuildingType;
                var row = e.Buildings.FirstOrDefault(x => x.BuildingType == type);
                if (row == null) e.Buildings.Add(row = new ResponseBuilding { BuildingType = type });
                row.BuildingCount = b.BuildingCount;
                row.BuildingsArea = areas[b.BuildingType];
                row.Details.Clear();
                row.Details.AddRange(b.Details.Select((d, i) => new ResponseBuildingDetail
                {
                    SortOrder = i + 1,
                    Code = d.Code.Trim(),
                    Function = d.Function.Trim(),
                    Area = d.Area,
                    Repetitions = d.Repetitions,
                    Note = StudyRules.Clean(d.Note)
                }));
            }

            e.CostItems.Clear();
            e.CostItems.AddRange(dto.CostItems.Select((c, i) => new ResponseCostItem
            {
                SortOrder = i + 1,
                Description = c.Description.Trim(),
                Unit = c.Unit.Trim(),
                Quantity = c.Quantity,
                UnitPrice = c.UnitPrice,
                Repetitions = c.Repetitions
            }));
        }
    }
}
