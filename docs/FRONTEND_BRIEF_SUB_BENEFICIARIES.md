# رسالة لمبرمج الواجهة: الجهات الفرعية (2026-12-10)

صارت «الجهة الفرعية» في طلب تجهيز الدراسة **قائمة مرتبطة بالجهة الرئيسية** بدلاً من نص حر، وتُدار من إعدادات الدراسات مثل الجهات الرئيسية. التعديل في الخادم فقط (ترحيل `Study_Sub_Beneficiaries`)؛ المطلوب في الواجهة أدناه.

## 1) صفحة إعدادات الدراسات: «الجهات الفرعية»

بجانب «الجهات المستفيدة» (الصلاحيات نفسها: `ViewStudyLookups` للعرض، و`Create/Edit/DeleteStudyLookup` للإدارة).

| الطريقة | المسار | الجسم / الرد |
|---|---|---|
| GET | `api/StudyLookups/SubBeneficiaries/GetAll?mainBeneficiaryId&activeOnly` | `[{ id, mainBeneficiaryId, mainBeneficiaryName, mainBeneficiaryCode, name, isActive, inUse }]` مرتبة بالجهة الرئيسية ثم الاسم |
| POST | `api/StudyLookups/SubBeneficiaries/Create` | `{ mainBeneficiaryId, name, isActive }` |
| PUT | `api/StudyLookups/SubBeneficiaries/Update/{id}` | الجسم نفسه |
| DELETE | `api/StudyLookups/SubBeneficiaries/Delete/{id}` | `{ message }` |

- الجدول: الجهة الرئيسية (مع رمزها)، اسم الجهة الفرعية، فعّالة، وتصفية بالجهة الرئيسية.
- النموذج: اختيار الجهة الرئيسية من `Beneficiaries/GetAll`، الاسم (≤ 200)، فعّالة.
- الاسم فريد **داخل جهته الرئيسية** فقط (اسم مكرر = 400).
- `inUse = true` (مختارة في طلبات): لا حذف ولا تغيير للجهة الرئيسية — أخفِ زر الحذف وعطّل اختيار الجهة الرئيسية في التعديل؛ التعطيل والتسمية مسموحان.
- حذف جهة رئيسية لها جهات فرعية يعود الآن 400 برسالة عربية.

## 2) نموذج طلب تجهيز الدراسة

- بعد اختيار الجهة الرئيسية حمّل `SubBeneficiaries/GetAll?mainBeneficiaryId={id}&activeOnly=true` واعرضها قائمةً اختيارية («بلا جهة فرعية» أول خيار).
- أرسل `subBeneficiaryId` (أو `null`). الخادم يأخذ الاسم من القائمة ويتجاهل `subBeneficiary`.
- عند تغيير الجهة الرئيسية فرّغ الجهة الفرعية (جهة فرعية لا تتبع الجهة الرئيسية = 400).
- في التعديل: إن كانت الجهة المحفوظة معطّلة فلن تظهر في `activeOnly` — أضفها خياراً وحيداً باسمها المحفوظ (`subBeneficiary`) كما تفعلون مع الجهة الرئيسية.
- **نص قديم:** طلب فيه `subBeneficiary` و`subBeneficiaryId = null` (لم يعد موجوداً في القاعدة الحالية بعد الترحيل، لكن قد يرد) — اعرضه للقراءة وأعد `subBeneficiary` كما هو ليبقى؛ اختيار جهة من القائمة يستبدله.

## 3) العرض

`subBeneficiary` (نص أو `null`) صار في `StudyRequestDto` (مع `subBeneficiaryId`)، و`StudyAssignmentDto`، و`StudyResponseDto`، و`StudyDiwanTransactionDto`. اعرضه تحت الجهة الرئيسية أو بجانبها في صفحات هذه المستندات وطباعتها.
