# موجز للواجهة: توقيع رئيس الفرع على اعتماد ضبط الجودة (2026-12-12)

## ما الذي تغيّر
بعد أن يعتمد قسم ضبط الجودة المشروع (`PUT StudyProjects/QualityApprove/{id}`) **لا ينتقل المشروع مباشرة إلى مخطط التنفيذ الزمني**.
يبقى في الخطوة 2 (`qualityPhase = 2`) بانتظار توقيع **رئيس الفرع**، في المسارين المركزي والإقليمي:

- **موافقة رئيس الفرع** ← الخطوة 3 (بانتظار مخطط التنفيذ الزمني)، ويُشعَر التخطيط وإدارة المشاريع وإدارة التصميم كما كان سابقاً عند اعتماد الجودة.
- **رفض رئيس الفرع (بسبب إلزامي)** ← يعود المشروع إلى ضبط الجودة: الخطوة 2 وقد مُسح اعتماد الجودة، فتستطيع الجودة فتح مراحلها أو إضافة مراحل أو إعادة المشروع إلى الأقسام أو الاعتماد من جديد (فيعود إلى رئيس الفرع).

## كيف تعرف الحالة
| الحالة | الشرط |
|---|---|
| عند ضبط الجودة | `qualityPhase == 2 && qualityApprovedAt == null` |
| بانتظار توقيع رئيس الفرع | `qualityPhase == 2 && qualityApprovedAt != null` |
| أعاده رئيس الفرع إلى الجودة | `qualityPhase == 2 && qualityApprovedAt == null && qualityBranchHeadReturnedAt > qualityReferredAt` |

`qualityPhaseName` يعطي النص الجاهز («اعتمده ضبط الجودة — بانتظار توقيع رئيس الفرع»).
في خط الخطوات: `chain.projectQualityAwaitingBranchHead = true` لعقدة «ضبط الجودة» (اعرضها كـ«بانتظار رئيس الفرع»).

## حقول جديدة في `StudyProjectDto`
- `qualityBranchHeadApprovedAt` — وقت توقيع رئيس الفرع (فارغ للمشاريع المعتمدة قبل هذا التغيير).
- `qualityBranchHeadReturnedAt`, `qualityBranchHeadReturnReason` — آخر رفض وسببه (اعرضه لقسم الجودة كتنبيه).
- `canApproveQualityAsBranchHead`, `canReturnQualityAsBranchHead` — في التفاصيل فقط، لمن حان دوره.
- `qualityApprovals` — سطرا التوقيع (ضبط الجودة ثم رئيس الفرع) بنفس شكل `StudyApprovalDto`، في التفاصيل فقط، لصاحب الرؤية الكاملة وقسم الجودة والموقّعين. فارغة قبل أول اعتماد.

أثناء الانتظار تكون `canApproveQuality`, `canReturnFromQuality`, `canAddStage`… كلها `false` (المراحل مقفلة).

## نقاط وصول جديدة
- `PUT api/StudyProjects/QualityBranchHead/{id}/Approve` — بلا جسم. سياسة `SignStudyAsBranchHead`.
- `PUT api/StudyProjects/QualityBranchHead/{id}/Return` — الجسم `{ "reason": "..." }` (إلزامي، ≤ 1000). نفس شكل `QualityReturn`.
- كلاهما يعيد `StudyProjectDto` المحدَّث.
- بديل عام: `StudyApprovals/Decide/{approvalId}` يعمل أيضاً على هذه السطور.

## «بانتظار توقيعي» وصاحب السطر
- نوع مالك جديد في `StudyApprovals/Pending` و`ByOwner`: `ownerType = 16`، `ownerTypeName = "اعتماد ضبط الجودة"`، `ownerId` = رقم المشروع. افتحه على صفحة المشروع (تبويب الجودة).
- الإشعار لرئيس الفرع: النوع `StudyApprovalRequested` (26)، `relatedEntityType = "StudyProject"`، العنوان «اعتماد ضبط جودة بانتظار توقيعك».

## مقترح واجهة
- في صفحة المشروع، تبويب/بطاقة ضبط الجودة: عند `canApproveQualityAsBranchHead` أظهر زرّي «توقيع الاعتماد» و«إعادة إلى ضبط الجودة» (مع حوار سبب)، واعرض `qualityApprovals` كبطاقات توقيع (الاسم، المسمى، التاريخ، صورة التوقيع إن وجدت).
- لقسم الجودة أثناء الانتظار: ملاحظة «بانتظار توقيع رئيس الفرع» بدلاً من أزرار الاعتماد.
- تقرير التواقيع (`study-signatures`): خيار جديد في فلتر «المستند» = «اعتماد ضبط الجودة» (يأتي من الخادم تلقائياً).
