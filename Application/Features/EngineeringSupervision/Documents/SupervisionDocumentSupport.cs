using Application.Common;
using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Features.EngineeringSupervision.Contracts;
using Application.Interfaces.EngineeringSupervision;
using Application.Interfaces.Identity;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;

namespace Application.Features.EngineeringSupervision.Documents
{
    /// <summary>
    /// ما تتشاركه عمليات الوثائق بكل أنواعها: التحميل بالحدّ وبصلاحية النوع، الرقم، من عليها، السجل، ورأس الـ DTO
    /// بأعلامه وتنبيهاته. تفاصيل الزيارة والحصر والمواد في مجلداتها.
    /// </summary>
    public class SupervisionDocumentSupport
    {
        private readonly ISupervisionDocumentService _service;
        private readonly ISupervisionNumberService _numbers;
        private readonly IUserService _users;
        private readonly SupervisionContractSupport _contracts;
        private readonly SupervisionKit _kit;

        public SupervisionDocumentSupport(ISupervisionDocumentService service, ISupervisionNumberService numbers, IUserService users,
            SupervisionContractSupport contracts, SupervisionKit kit)
        {
            _service = service;
            _numbers = numbers;
            _users = users;
            _contracts = contracts;
            _kit = kit;
        }

        // ════════════════════ التحميل ════════════════════

        /// <param name="kind">نوع الصفحة التي طلبتها: رقم وثيقة من نوع آخر «غير موجود» فيها</param>
        public async Task<SupervisionDocument> LoadAsync(int id, Viewer viewer, SupervisionDocumentKind? kind = null)
        {
            var document = await _service.GetByIdAsync(id);
            if (document == null || (kind != null && document.Kind != kind)) throw NotFound(kind);
            SupervisionRules.EnsureInScope(viewer, document.Project.BranchId);
            if (!SupervisionDocumentRules.CanView(document.Kind, IsMine(document, viewer), viewer))
                throw new UnauthorizedAccessException("لا تملك صلاحية عرض هذا النوع من الوثائق");
            return document;
        }

        /// <summary>مسودة يُعمل عليها: مشروعها مفتوح ولم تُؤرشف</summary>
        public async Task<SupervisionDocument> LoadDraftAsync(int id, Viewer viewer, SupervisionDocumentKind? kind = null)
        {
            var document = await LoadAsync(id, viewer, kind);
            SupervisionRules.EnsureOpen(document.Project);
            return document.Status switch
            {
                SupervisionDocumentStatus.Draft => document,
                SupervisionDocumentStatus.Archived => throw new InvalidOperationException("الوثيقة مؤرشفة — أعدها إلى مسودة بسبب لتعديلها"),
                _ => throw new InvalidOperationException("الوثيقة ملغاة — أعدها إلى مسودة أولاً")
            };
        }

        public static KeyNotFoundException NotFound(SupervisionDocumentKind? kind) => new(kind switch
        {
            SupervisionDocumentKind.FieldVisit => "الزيارة غير موجودة",
            SupervisionDocumentKind.QuantityReport => "محضر الحصر غير موجود",
            SupervisionDocumentKind.MaterialReport => "تقرير مطابقة المواد غير موجود",
            _ => "الوثيقة غير موجودة"
        });

        public static bool IsMine(SupervisionDocument document, Viewer viewer) => document.Approvals.Any(a => a.UserId == viewer.Id);

        /// <summary>عقد موقّع مشروعه مفتوح: للزيارات والحصر والمواد (والمفسوخ منها يُنبَّه عليه ولا يُمنع)</summary>
        public async Task<SupervisionContract> SignedContractAsync(int contractId, Viewer viewer)
        {
            var contract = await _contracts.LoadOpenAsync(contractId, viewer);
            if (!SupervisionDocumentRules.IsSigned(contract.Status))
                throw new InvalidOperationException($"العقد {SupervisionRules.Name(contract.Status)} — الوثائق الميدانية لعقد موقّع");
            return contract;
        }

        /// <summary>الأرشفة والتراجع عنها: صلاحيتهما واحدة لكل الأنواع، ومعها رؤية النوع (فحصها LoadAsync، ومن يُدخل نتائج زيارته وحدها لا يؤرشفها)</summary>
        public static void EnsureCanArchive(SupervisionDocument document, Viewer viewer)
        {
            if (!viewer.Has(SupervisionPermissions.ArchiveDocument) || !viewer.Has(SupervisionDocumentRules.PermissionsOf(document.Kind).View))
                throw new UnauthorizedAccessException("لا تملك صلاحية أرشفة هذا النوع من الوثائق");
        }

        public async Task EnsureNoAttachmentsAsync(SupervisionDocument document)
        {
            if (await _service.HasAttachmentsAsync(document.Id))
                throw new InvalidOperationException("للوثيقة مرفقات — احذفها أولاً");
        }

        // ════════════════════ الإنشاء ════════════════════

        /// <summary>رأس مسودة بلا رقم؛ الرقم يُؤخذ أخيراً (NumberAsync) كي لا يضيع مع نموذج مرفوض</summary>
        public static SupervisionDocument New(SupervisionDocumentKind kind, SupervisionProject project, SupervisionContract? contract, Viewer viewer) => new()
        {
            Kind = kind,
            ProjectId = project.Id,
            Project = project,
            ContractId = contract?.Id,
            Contract = contract,
            Status = SupervisionDocumentStatus.Draft,
            CreatedByUserId = viewer.Id,
            CreatedAt = DateTime.Now
        };

        /// <summary>الرقم التالي لنوعها في سنة تسجيلها (حذف المسودة يترك فراغاً كوثائق الدراسات)</summary>
        public async Task NumberAsync(SupervisionDocument document)
        {
            var year = document.CreatedAt.Year;
            document.Number = SupervisionDocumentRules.Number(document.Kind, year, await _numbers.NextAsync(document.Kind, year));
        }

        /// <summary>رأس كل وثيقة: المصدر ورقم الورقة وتاريخها وملخصها</summary>
        public static void ApplyHeader(SupervisionDocument document, int source, string? paperNumber, DateTime date, string? summary)
        {
            document.Source = (SupervisionDocumentSource)source;
            document.PaperNumber = SupervisionRules.Clean(paperNumber);
            document.DocumentDate = date.Date;
            document.Summary = SupervisionRules.Clean(summary);
        }

        // ════════════════════ من عليها ════════════════════

        /// <summary>يستبدل من على الوثيقة بترتيبهم؛ null = بلا تغيير</summary>
        public async Task SetPeopleAsync(SupervisionDocument document, IReadOnlyList<SupervisionPersonFormDto>? people)
        {
            if (people == null) return;
            var known = document.Approvals.Where(a => a.UserId != null).Select(a => a.UserId!.Value).ToHashSet();
            await EnsureEmployeesAsync(people.Select(p => p.UserId), known, document.Project.BranchId);
            document.Approvals.Clear();
            document.Approvals.AddRange(people.Select((p, i) => new SupervisionApproval
            {
                SortOrder = i + 1,
                UserId = p.UserId is > 0 ? p.UserId : null,
                PersonName = p.UserId is > 0 ? null : p.Name!.Trim(),
                Title = SupervisionRules.Clean(p.Title)
            }));
        }

        public async Task SetMembersAsync(SupervisionDocument document, IReadOnlyList<SupervisionCommitteeMemberFormDto> members)
        {
            var known = document.Members.Where(m => m.UserId != null).Select(m => m.UserId!.Value).ToHashSet();
            await EnsureEmployeesAsync(members.Select(m => m.UserId), known, document.Project.BranchId);
            document.Members.Clear();
            document.Members.AddRange(members.Select((m, i) => new SupervisionCommitteeMember
            {
                SortOrder = i + 1,
                UserId = m.UserId is > 0 ? m.UserId : null,
                PersonName = m.UserId is > 0 ? null : m.Name!.Trim(),
                Role = (SupervisionCommitteeRole)m.Role,
                JobTitle = SupervisionRules.Clean(m.JobTitle)
            }));
        }

        /// <summary>موظفون نشطون من فرع الإشراف بلا تكرار؛ ومن كان على الوثيقة يبقى ولو عُطّل حسابه أو نُقل</summary>
        private async Task EnsureEmployeesAsync(IEnumerable<int?> userIds, IReadOnlySet<int> known, int branchId)
        {
            HashSet<int> seen = [];
            foreach (var id in userIds.Where(id => id is > 0).Select(id => id!.Value))
            {
                if (!seen.Add(id)) throw new InvalidOperationException("موظف مكرر — يُذكر مرة واحدة على الوثيقة");
                if (!known.Contains(id)) SupervisionRules.EnsureBranchEmployee(await _users.GetByIdAsync(id), branchId, "موظف على الوثيقة");
            }
        }

        // ════════════════════ السجل ════════════════════

        /// <summary>«محضر حصر الكميات P04-26-0003»</summary>
        public static string Label(SupervisionDocument document) => $"{SupervisionRules.Name(document.Kind)} {document.Number}";

        public Task LogAsync(SupervisionDocument document, SupervisionLogAction action, string verb, string? details = null) =>
            _kit.LogAsync(document.Project, SupervisionEntityType.Document, document.Id, action, $"{verb} {Label(document)}",
                document.Contract is { } contract
                    ? string.Join("\n", new[] { $"العقد: {SupervisionContractSupport.Label(contract)}", details }.Where(x => !string.IsNullOrEmpty(x)))
                    : details);

        // ════════════════════ الـ DTO ════════════════════

        /// <summary>الأسماء والأعلام (القائمة والتفاصيل)</summary>
        public static SupervisionDocumentDto Complete(SupervisionDocumentDto dto, Viewer viewer)
        {
            var (kind, status) = ((SupervisionDocumentKind)dto.Kind, (SupervisionDocumentStatus)dto.Status);
            var permissions = SupervisionDocumentRules.PermissionsOf(kind);
            dto.KindName = SupervisionRules.Name(kind);
            dto.PaperCode = SupervisionDocumentRules.PaperCode(kind);
            dto.SourceName = SupervisionRules.Name((SupervisionDocumentSource)dto.Source);
            dto.StatusName = SupervisionRules.Name(status);
            SupervisionContractStatus? contractStatus = null;
            if (dto.Contract is { } contract)
            {
                contractStatus = (SupervisionContractStatus)contract.Status;
                contract.StatusName = SupervisionRules.Name(contractStatus.Value);
                contract.PlannedEndDate = SupervisionRules.PlannedEnd(contract.CommencementDate, contract.DurationDays);
            }

            var open = SupervisionRules.IsOpen((SupervisionProjectStatus)dto.ProjectStatus) && SupervisionRules.InScope(viewer, dto.BranchId);
            var draft = status == SupervisionDocumentStatus.Draft;
            dto.CanEdit = draft && open && viewer.Has(permissions.Edit);
            dto.CanDelete = draft && open && dto.AttachmentsCount == 0 && viewer.Has(permissions.Delete);
            dto.CanAttach = status != SupervisionDocumentStatus.Cancelled && open
                && (viewer.Has(permissions.Edit) || SupervisionDocumentRules.IsOwnVisit(kind, dto.IsMine, viewer));
            dto.ArchiveBlockedReason = draft
                ? SupervisionDocumentRules.ArchiveProblem(kind, dto.HasSignedScan, dto.ResultsEntered, contractStatus, dto.Contract?.CommencementDate, dto.EffectiveDate)
                : null;
            var archives = open && viewer.Has(SupervisionPermissions.ArchiveDocument) && viewer.Has(permissions.View);
            dto.CanArchive = draft && archives && dto.ArchiveBlockedReason == null;
            dto.CanReturnToDraft = archives && SupervisionDocumentRules.ReturnProblem(kind, status, contractStatus) == null;
            return dto;
        }

        /// <summary>رأس الوثيقة كاملاً: من عليها وأعضاء لجنتها وتنبيهاتها</summary>
        public async Task<SupervisionDocumentDto> HeaderAsync(int id, Viewer viewer)
        {
            var dto = Complete(await _service.GetDtoAsync(id, viewer.Id) ?? throw NotFound(null), viewer);
            dto.People = (await _service.GetPeopleAsync([id])).GetValueOrDefault(id) ?? [];
            if (dto.Kind == (int)SupervisionDocumentKind.ExecutionCommittee)
            {
                dto.Members = await _service.GetMembersAsync(id);
                foreach (var member in dto.Members) member.RoleName = SupervisionRules.Name((SupervisionCommitteeRole)member.Role);
            }
            dto.Warnings = await WarningsAsync(dto);
            return dto;
        }

        /// <summary>تنبيهات لا تمنع: ورق حدث في الواقع يُؤرشف كما هو، وما لا يتسق منه يُذكر</summary>
        private async Task<List<string>> WarningsAsync(SupervisionDocumentDto dto)
        {
            List<string> warnings = [];
            if (dto.Contract is not { } contract || dto.Status == (int)SupervisionDocumentStatus.Cancelled) return warnings;
            var kind = (SupervisionDocumentKind)dto.Kind;
            if (SupervisionDocumentRules.NeedsContract(kind) && contract.ContractDate is DateTime signed && dto.DocumentDate < signed)
                warnings.Add($"تاريخ الوثيقة قبل توقيع العقد ({signed:yyyy/MM/dd})");
            if (!SupervisionDocumentRules.IsGeneral(kind) && contract.Status == (int)SupervisionContractStatus.Terminated)
                warnings.Add("العقد مفسوخ");
            if (kind == SupervisionDocumentKind.Commencement)
            {
                if (contract.CertifiedDate is DateTime certified && dto.EffectiveDate < certified)
                    warnings.Add($"تاريخ المباشرة قبل تصديق العقد ({certified:yyyy/MM/dd})");
                if (dto.SiteHandoverDate > dto.EffectiveDate) warnings.Add("تاريخ تسليم الموقع بعد تاريخ المباشرة");
            }
            if (kind == SupervisionDocumentKind.EndOfWorks)
            {
                if (dto.EffectiveDate is DateTime ended && contract.PlannedEndDate is DateTime planned && ended > planned)
                    warnings.Add($"تأخر الانتهاء {SupervisionRules.DaysText((ended - planned).Days)} عن الإنجاز التعاقدي ({planned:yyyy/MM/dd})");
                if (await _service.CountOpenFindingsAsync(contract.Id) is > 0 and var open)
                    warnings.Add($"ملاحظات ما زالت مفتوحة على العقد: {open}");
            }
            return warnings;
        }
    }
}
