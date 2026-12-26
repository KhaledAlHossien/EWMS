using Application.Features.CentralStudies.Responses;
using Application.Features.CentralStudies.Schedules;
using Application.Interfaces.CentralStudies;
using Application.Interfaces.Identity;
using Domain.Entities.CentralStudiesBranch;
using Domain.Enums.CentralStudiesBranch;

namespace Application.Features.CentralStudies.Approvals
{
    /// <summary>
    /// قرار سطر توقيع: مصدر واحد لـ StudyApprovals/Decide ولموافقة الجدول الزمني لتنفيذ المشروع وإعادته (Schedule/{id}/Approve|Return).
    /// يفحص الدور والترتيب والحدّ، ويحفظ القرار ونسخة التوقيع، وينقل القرار النهائي إلى المستند، ثم السجل والإشعارات.
    /// </summary>
    public class StudyApprovalDecider
    {
        private readonly IStudyApprovalService _service;
        private readonly IUserSignatureService _signatures;
        private readonly IStudyResponseService _responses;
        private readonly StudyKit _kit;
        private readonly StudyScheduleSupport _schedule;
        private readonly Projects.StudyQualityApprovalSupport _quality;
        private readonly Projects.StudyProjectCreator _creator;

        public StudyApprovalDecider(IStudyApprovalService service, IUserSignatureService signatures, IStudyResponseService responses,
            StudyKit kit, StudyScheduleSupport schedule, Projects.StudyQualityApprovalSupport quality, Projects.StudyProjectCreator creator)
        {
            _creator = creator;
            _quality = quality;
            _service = service;
            _signatures = signatures;
            _responses = responses;
            _kit = kit;
            _schedule = schedule;
        }

        private async Task NotifyFollowersAsync(StudyProject project, bool schedule, StudyApproval row, bool? final, string signer)
        {
            var role = StudyRules.Name(row.SignerRole);
            var subject = schedule ? "الجدول الزمني لتنفيذ المشروع" : "اعتماد ضبط الجودة";
            var (title, message) = final switch
            {
                true when schedule => ("اكتملت تواقيع الجدول الزمني لتنفيذ المشروع", "الخطوة التالية الطباعة والأرشفة"),
                true when StudyRules.CompletesAtQuality(project) => ("اكتمل إصدار مشروع دراسات", $"وقّع رئيس الفرع اعتماد ضبط الجودة — اكتمل الإصدار V{project.Version}"),
                true => ("وقّع رئيس الفرع اعتماد ضبط الجودة", "الخطوة التالية رفع الجدول الزمني لتنفيذ المشروع"),
                false when schedule => ("أُعيد الجدول الزمني لتنفيذ المشروع", $"أعاده {signer} بصفة {role}: {row.Note}"),
                false => ("أعاد رئيس الفرع المشروع إلى ضبط الجودة", $"أعاده {signer}: {row.Note}"),
                null => ($"توقيع على {subject}", $"وقّع {signer} بصفة {role}")
            };
            await _kit.NotifyProjectFollowersAsync(project, title, message);
        }

        /// <summary>إنشاء المشروع تلقائياً عند اعتماد أمر البدء؛ مانع (تكليف بلا كود، كود مستخدم…) يُسجَّل ولا يُفشل التوقيع</summary>
        private async Task<bool> TryCreateProjectAsync(ApprovalOwner owner, Common.Viewer viewer)
        {
            try
            {
                var order = await _creator.LoadOrderAsync(owner.Id);
                await _creator.EnsureCreatableAsync(order);
                await _creator.CreateAsync(order, viewer, Projects.StudyProjectCreator.AutoSpec(order), automatic: true);
                return true;
            }
            catch (Exception e) when (e is InvalidOperationException or UnauthorizedAccessException)
            {
                await _kit.LogAsync(owner.RequestId, StudyEntityType.StartOrder, owner.Id, StudyLogAction.Edited,
                    $"تعذّر إنشاء المشروع تلقائياً من أمر البدء {owner.Number} — يُنشأ يدوياً", e.Message);
                return false;
            }
        }

        /// <returns>السطر بعد القرار</returns>
        public async Task<StudyApproval> DecideAsync(int rowId, StudyDecision decision, string? note)
        {
            var viewer = await _kit.ViewerAsync();
            var row = await _service.GetWithOwnerAsync(rowId) ?? throw new KeyNotFoundException("سطر التوقيع غير موجود");
            var owner = ApprovalOwner.Of(row);
            StudyRules.EnsureInScope(viewer, owner.BranchId);
            // معاملة الديوان لا تُوقَّع هنا: رئيس الفرع يحدد قرار المركز من صفحتها (StudyDiwanTransactions/Refer أو Return)
            if (owner.Type == StudyEntityType.DiwanTransaction)
                throw new InvalidOperationException("معاملة الديوان يقرّر فيها رئيس الفرع من صفحتها: إحالة إلى مدير المشاريع بموافقة أو برفض، أو إعادة إلى الديوان");
            // الجدول الزمني لتنفيذ المشروع: تسليم معلّق أو أرشفة توقف قراره (400 بسبب واضح)
            if (owner.Type == StudyEntityType.ExecutionSchedule)
                StudyScheduleRules.EnsureDecisionAllowed(row.ScheduleProject!, await _schedule.HandoverPendingAsync(owner.Id));

            var siblings = await _service.GetForOwnerAsync(owner.Type, owner.Id);
            var current = siblings.First(s => s.Id == row.Id);
            if (!StudyKit.CanDecide(viewer, current, siblings, owner))
                throw new UnauthorizedAccessException(Explain(viewer, row, siblings, owner));

            // إشعار الرد: لا يعتمد طرف قبل أن يكتب جزءه (الرفض متاح دائماً)
            if (owner.Type == StudyEntityType.Response && StudyRules.IsPositive(decision))
            {
                var response = await _responses.GetByIdAsync(owner.Id) ?? throw new KeyNotFoundException("إشعار الرد غير موجود");
                if (StudyResponseParts.BlockedApproval(response, row.SignerRole) is { } blocked)
                    throw new InvalidOperationException(blocked);
            }
            var now = DateTime.Now;
            row.Decision = decision;
            row.SignerUserId = viewer.Id;
            row.JobTitle = viewer.User.Role?.Name;
            row.SignatureId = await _signatures.GetCurrentIdAsync(viewer.Id);
            row.DecidedAt = now;
            row.Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

            // حالة المستند بعد القرار
            var decisions = siblings.Select(s => s.Id == row.Id ? decision : s.Decision).ToList();
            bool? final = decision == StudyDecision.Rejected ? false
                : decisions.All(StudyRules.IsPositive) ? true
                : null;
            if (final is bool approved) ApplyFinal(row, approved, decisions, now);

            await _service.SaveAsync();

            var schedule = owner.Type == StudyEntityType.ExecutionSchedule;
            var quality = owner.Type == StudyEntityType.QualityApproval;
            // سجل المخطط واعتماد الجودة في سجل المشروع (كباقي خطواته)
            var (logType, label) = schedule
                ? (StudyEntityType.Project, $"الجدول الزمني لتنفيذ المشروع {owner.Number}")
                : quality ? (StudyEntityType.Project, $"اعتماد ضبط الجودة للمشروع {owner.Number}")
                : (owner.Type, $"{StudyRules.Name(owner.Type)} {owner.Number}");
            var verb = decision == StudyDecision.Rejected ? StudyLogAction.Rejected : StudyLogAction.Approved;
            await _kit.LogAsync(owner.RequestId, logType, owner.Id, verb,
                $"{StudyRules.Name(decision)} بصفة {StudyRules.Name(row.SignerRole)} على {label}", row.Note);
            // رد معدّل بعد رفض مركزي: اعتماده يعيد المعاملة إلى الديوان لصادر جديد (NotifyNextStepAsync أدناه يُشعر موظفيه)
            if (final == true && row.Response?.DiwanTransaction is { Stage: StudyDiwanStage.ReadyToResend } ready)
                await _kit.LogAsync(owner.RequestId, StudyEntityType.DiwanTransaction, ready.Id, StudyLogAction.Edited,
                    $"اعتُمد إشعار الرد المعدّل — معاملة الديوان {ready.TransactionNumber} جاهزة لصادر جديد");

            if (final is bool done)
            {
                if (quality)
                {
                    if (done) await _kit.LogAsync(owner.RequestId, logType, owner.Id, StudyLogAction.Approved, $"اعتُمدت خطوة ضبط الجودة للمشروع {owner.Number} بتوقيع رئيس الفرع");
                    else await _kit.LogAsync(owner.RequestId, logType, owner.Id, StudyLogAction.Rejected, $"أعاد رئيس الفرع المشروع {owner.Number} إلى ضبط الجودة", row.Note);
                    await _quality.NotifyDecidedAsync(owner.Id, done, row.Note);
                }
                else if (schedule)
                {
                    if (done) await _kit.LogAsync(owner.RequestId, logType, owner.Id, StudyLogAction.Approved, $"اعتُمد {label} بكامل تواقيعه");
                    await _schedule.NotifyDecidedAsync(owner.Id, done, row.Note, row.SignerRole);
                }
                else
                {
                    if (done)
                    {
                        await _kit.LogAsync(owner.RequestId, owner.Type, owner.Id, StudyLogAction.Approved, $"اعتُمد {label} نهائياً");
                        // أمر البدء: يُنشأ المشروع فوراً (2026-12-20)؛ إن تعذّر بقي الإنشاء اليدوي وأُعلم من يصدره
                        if (owner.Type != StudyEntityType.StartOrder || !await TryCreateProjectAsync(owner, viewer))
                            await _kit.NotifyNextStepAsync(owner.Type, owner.Id);   // لمن يصدر المستند التالي
                    }
                    await _kit.NotifyDecisionAsync(owner, done, row.Note);
                }
            }
            else
            {
                await _kit.NotifyNextSignersAsync(owner with { Pending = true });
            }
            // متابعة المشروع (إدارة المشاريع): كل توقيع على الجدول الزمني لتنفيذ المشروع أو على اعتماد ضبط الجودة
            if ((schedule ? row.ScheduleProject : quality ? row.QualityProject : null) is { } followed)
                await NotifyFollowersAsync(followed, schedule, row, final, viewer.User.FullName);

            return (await _service.GetForOwnerAsync(owner.Type, owner.Id)).First(s => s.Id == row.Id);
        }

        /// <summary>القرار النهائي ينتقل إلى المستند (وللـ CDA إلى النسخة والمخطط، وللمشروع يكتمل)</summary>
        private static void ApplyFinal(StudyApproval row, bool approved, List<StudyDecision> decisions, DateTime now)
        {
            var status = approved ? StudyDocumentStatus.Approved : StudyDocumentStatus.Rejected;
            if (row.Assignment != null) { row.Assignment.Status = status; row.Assignment.UpdatedAt = now; }
            else if (row.Response != null)
            {
                row.Response.Status = status;
                row.Response.UpdatedAt = now;
                // الرد قيد التعديل بعد رفض مركزي: اعتماده = المعاملة جاهزة لصادر جديد؛ رفضه = يعود إلى القسم المتابع (تعديل فني)
                if (row.Response.DiwanTransaction is { } revised && StudyRules.InDiwanRevision(revised.Stage))
                {
                    revised.Stage = approved ? StudyDiwanStage.ReadyToResend : StudyDiwanStage.TechnicalRevision;
                    revised.Status = StudyRules.StatusOf(revised.Stage);
                    revised.UpdatedAt = now;
                }
            }
            else if (row.StartOrder != null) { row.StartOrder.Status = status; row.StartOrder.UpdatedAt = now; }
            else if (row.DesignApproval is { } cda)
            {
                cda.Decision = !approved ? StudyDecision.Rejected
                    : decisions.Contains(StudyDecision.ApprovedWithNotes) ? StudyDecision.ApprovedWithNotes
                    : StudyDecision.Approved;
                cda.UpdatedAt = now;
                cda.Version.Status = approved ? DrawingStatus.Approved : DrawingStatus.Rejected;
                // مخطط له نسخة معتمدة سابقاً يبقى معتمداً إن رُفضت نسخة لاحقة
                if (approved || cda.Version.Drawing.Status != DrawingStatus.Approved)
                    cda.Version.Drawing.Status = cda.Version.Status;
                cda.Version.Drawing.UpdatedAt = now;
            }
            else if (row.ScheduleProject is { } schedule)
            {
                // الجدول الزمني لتنفيذ المشروع (2026-12-10): اكتمال تواقيعه = الموافقة (آخر موقّع ونسخة توقيعه)، وأي رفض يعيده إلى التخطيط بسببه
                if (approved)
                {
                    schedule.ScheduleApprovedAt = now;
                    schedule.ScheduleApprovedByUserId = row.SignerUserId;
                    schedule.ScheduleSignatureId = row.SignatureId;
                }
                else
                {
                    schedule.QualityPhase = StudyQualityPhase.QualityApproved;
                    schedule.ScheduleReturnedAt = now;
                    schedule.ScheduleReturnReason = row.Note;
                }
                schedule.UpdatedAt = now;
            }
            else if (row.QualityProject is { } qualityProject)
            {
                // اعتماد ضبط الجودة (2026-12-12): توقيع رئيس الفرع = الخطوة 3، ورفضه = عودة إلى ضبط الجودة بسببه
                Projects.StudyQualityApprovalSupport.ApplyFinal(qualityProject, approved, row.Note, now);
            }
            else if (row.Project is { } project && approved)
            {
                project.Status = StudyProjectStatus.Completed;
                project.ActualEndDate ??= now.Date;
                project.UpdatedAt = now;
            }
            else if (row.Project is { } rejected)
            {
                // رفض تسليم المشروع يعيده إلى الأقسام: يُصحَّح العمل ثم يمرّ بضبط الجودة من جديد (خطوة إلزامية)
                rejected.QualityPhase = StudyQualityPhase.Execution;
                rejected.UpdatedAt = now;
            }
        }

        /// <summary>سبب واضح لرفض التوقيع</summary>
        public static string Explain(Common.Viewer viewer, StudyApproval row, List<StudyApproval> siblings, ApprovalOwner owner)
        {
            if (!owner.Pending) return "المستند ليس بانتظار الاعتماد";
            if (row.Decision != StudyDecision.Pending) return "صدر القرار على هذا السطر مسبقاً";
            if (!viewer.Has(StudyRules.SignPermission(row.SignerRole))) return $"لا تملك صلاحية التوقيع بصفة {StudyRules.Name(row.SignerRole)}";
            if (StudyRules.IsDepartmentRole(row.SignerRole) && !StudyRules.InDepartment(viewer, owner.RoleDepartmentId))
                return $"يوقّع بصفة {StudyRules.Name(row.SignerRole)} موظفو القسم المعني بالمستند فقط";
            if (siblings.Any(s => s.SortOrder < row.SortOrder && !StudyRules.IsPositive(s.Decision))) return "لم يوقّع من قبلك في الترتيب بعد";
            return "وقّعت على هذا المستند بصفة أخرى — لا يوقّع الشخص مرتين على المستند نفسه";
        }
    }
}
