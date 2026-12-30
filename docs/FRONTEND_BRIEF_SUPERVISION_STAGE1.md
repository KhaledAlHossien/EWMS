# موجز للواجهة: فرع الإشراف الهندسي — المرحلة 1 (2026-12-26)

ميزة جديدة كاملة، والتعديل في الخادم فقط. اسم الـ migration هو `Engineering_Supervision_Stage1`. لا تغيير يكسر شيئاً في الصفحات الحالية.

## 1. ماذا تفعل هذه المرحلة

يبدأ عمل فرع الإشراف بعد أن يسلّم فرع الدراسات مشروعه:

1. تظهر الدراسة المسلَّمة في قائمة «جاهز للتنفيذ».
2. عند وصول رقم أمر التنفيذ وتاريخه يُفتح مشروع الإشراف، ويُختار له الفرع التنفيذي والموظف المتابع.
3. يُستورد جدول الكميات من Excel.
4. تُدخل العقود مع المقاولين وبنودها، ثم يُسجَّل توقيعها وتصديقها. للمشروع الواحد عدة عقود.
5. تُسجَّل الكفالات، وينبّه النظام قبل انتهائها.

الزيارات الميدانية والكشوف والاستلام والمناقصات في مراحل لاحقة (القسم 15).

## 2. الصفحات المقترحة

قسم جديد في الشريط الجانبي: «الإشراف الهندسي».

| الصفحة | المسار المقترح | تظهر لمن يملك |
|---|---|---|
| مشاريع الإشراف | `/supervision/projects` و`/supervision/projects/:id` | `ViewSupervisionProjects` |
| جاهز للتنفيذ | `/supervision/ready` | `ViewStudiesReadyForExecution` أو `CreateSupervisionProject` |
| العقود | `/supervision/contracts` و`/supervision/contracts/:id` | `ViewSupervisionContracts` |
| الكفالات | `/supervision/guarantees` | `ViewSupervisionGuarantees` |
| المقاولون | `/supervision/contractors` و`/supervision/contractors/:id` | `ViewSupervisionContractors` |
| إعدادات الإشراف والأفرع التنفيذية | `/supervision/settings` | `ViewSupervisionSettings` أو `ViewSupervisionExecutingBranches` |

صفحة المشروع بتبويبات، ولكل تبويب شرط ظهوره:

| التبويب | يظهر إذا | يُقرأ من |
|---|---|---|
| البيانات | دائماً | `SupervisionProjects/Get/{id}` |
| ملف الدراسة | `canViewStudyFiles` | `SupervisionProjects/Study/{id}` |
| جدول الكميات | `ViewSupervisionBoqs` | `SupervisionBoqs/ByProject/{id}` |
| العقود | `ViewSupervisionContracts` | `SupervisionContracts/GetAll?projectId={id}` |
| الكفالات | `ViewSupervisionGuarantees` | `SupervisionGuarantees/GetAll?projectId={id}` |
| المرفقات | دائماً | `SupervisionAttachments/ByOwner?ownerType=1&ownerId={id}` |
| السجل | `ViewSupervisionActivityLog` | `SupervisionActivityLogs/ByProject/{id}` |

## 3. قواعد عامة

- **شكل الردود كاملاً في Swagger** (`/swagger`). هنا ما يحتاج شرحاً فقط.
- **الأسماء العربية من الخادم:** كل قيمة ثابتة تأتي رقماً واسماً (`status` و`statusName`). وقوائم الاختيار كلها من `GET api/SupervisionLookups/Enums`، وفيه: `projectStatus`، `workType`، `currency`، `contractorKind`، `contractorStatus`، `contractStatus`، `guaranteeKind`، `guaranteeForm`، `guaranteeStatus`، `attachmentKind`، `entityType`، `logAction`. كل عنصر `{value, name}`. يقرؤه من يملك عرض المشاريع أو العقود أو الكفالات أو المقاولين.
- **الأزرار من الأعلام:** الخادم يحسب `can…` و`allowedStatuses` لكل سجل من الصلاحية والحدّ والحالة معاً. اعرض الزر حسب العَلَم، ولا تُعد الحساب في الواجهة.
- **`rowVersion`:** يأتي مع كل سجل قابل للتعديل. أعِده كما هو مع كل تعديل أو تغيير حالة. إن سبقك مستخدم آخر رد الخادم بـ 400 ونصها «عدّل مستخدم آخر هذا السجل بعد أن فتحته — أعد تحميله ثم أعد المحاولة».
- **التواريخ يوم بلا وقت.** لا يُقبل ما قبل 2024/12/08 كبقية النظام. ولا يُقبل المستقبل في: أمر التنفيذ، توقيع العقد وتصديقه، إصدار الكفالة، قرار الكفالة.
- **الدقة:** الكميات حتى 3 منازل عشرية، والأسعار والمبالغ حتى منزلتين.
- **القوائم المرقّمة:** `page` و`pageSize` (الافتراضي 20 والأقصى 100). الرد `{items, totalCount, page, pageSize, totalPages}`.
- **الأخطاء** بالشكل المعتاد `{statusCode, message, errors: [{property, message}]}`، وكل الرسائل عربية. عنوان الحقل يأتي مثل `Dto.ExecutionOrderNumber`، وفي البنود مثل `Dto.Items[2].Unit` ورسالته «البند 3: …».
- **الفرع:** المستخدم العادي محصور بفرعه تلقائياً ولا يرسل `branchId`. من يرى المؤسسة كلها (`ViewOrganizationDashboard` أو SuperAdmin) يختار الفرع: يرسله عند إنشاء مشروع أو فرع تنفيذي، وفي `SupervisionSettings` و`SupervisionLookups/Employees`، ويستعمله فلتراً في القوائم. بلا اختيار يرد الخادم «اختر فرع الإشراف». سجل المقاولين مشترك بين الأفرع ولا فرع له.
- **التحديث اللحظي:** موضوع جديد اسمه `supervision`، أضفه إلى `LiveTopic`. المفاتيح: `SupervisionProject:7`، `SupervisionContract:4`، `SupervisionGuarantee:2`، `SupervisionBoq:7`، `SupervisionContractor:4`. كل تغيير داخل المشروع (عقد أو كفالة أو جدول أو مرفق) يحمل مفتاح المشروع أيضاً، فيكفي صفحة المشروع مفتاحه.

## 4. المشاريع — `api/SupervisionProjects`

| الطلب | الصلاحية | ملاحظات |
|---|---|---|
| `GET ReadyStudies?search&governorateCode&page&pageSize` | `ViewStudiesReadyForExecution` أو `CreateSupervisionProject` | الدراسات المسلَّمة التي لم يُفتح لها مشروع، الأحدث أولاً |
| `GET GetAll` | `ViewSupervisionProjects` | الفلاتر أدناه |
| `GET Get/{id}` | `ViewSupervisionProjects` | |
| `POST Create` | `CreateSupervisionProject` | |
| `PUT Update/{id}` | `EditSupervisionProject` | |
| `PUT Status/{id}` | `ChangeSupervisionProjectStatus` | `{status, reason?, rowVersion}` |
| `DELETE Delete/{id}` | `DeleteSupervisionProject` | للمُدخل خطأً فقط (`canDelete`) |

**فلاتر `GetAll`:** `search` (الكود أو الاسم أو الجهة أو رقم أمر التنفيذ)، `status`، `branchId`، `executingBranchId`، `siteId`، `followerUserId`، `mine=true` (المشاريع التي أتابعها)، `governorateCode`، `workType`، و`from`/`to` على تاريخ أمر التنفيذ.

### نموذج الفتح والتعديل

```json
{
  "branchId": null,
  "studyProjectId": 1,
  "executingBranchId": 9,
  "siteId": null,
  "followerUserId": 51,
  "executionOrderNumber": "125/ت",
  "executionOrderDate": "2026-12-23",
  "ownerContractNumber": null,
  "ownerContractDate": null,
  "notes": null,
  "rowVersion": null
}
```

- **رقم أمر التنفيذ وتاريخه إلزاميان.** هذا قرار الإدارة: لا يُفتح مشروع قبل وصولهما.
- **من دراسة:** زر «فتح مشروع إشراف» في صفحة «جاهز للتنفيذ» يمرر `studyProjectId`. الهوية (الاسم والكود والجهة والمحافظة والمنطقة ونوع العمل) تُنسخ في الخادم ولا تُعدَّل بعدها، فاعرضها للقراءة فقط. إن كان للدراسة موقع أُخذ منها، وإلا يُختار `siteId` من سجل المواقع.
- **مشروع قائم بلا دراسة:** يُرسل بلا `studyProjectId`، وتُضاف إليه الهوية: `code`، `name`، `ownerBeneficiaryId` أو `ownerName`، `subBeneficiaryId` أو `subOwnerName`، `governorateCode`، `area`، `workType`. الإلزامي: الكود، الاسم، الجهة المالكة، المحافظة، نوع العمل. الكود لا يتكرر داخل الفرع.
- **القوائم اللازمة:** الأفرع التنفيذية `SupervisionExecutingBranches/GetAll?activeOnly=true`، المتابع `SupervisionLookups/Employees`، المواقع والجهات المستفيدة من مساراتها الحالية (صارت مفتوحة لمن ينشئ مشروع إشراف أو يعدّله).
- **الموظف المتابع** اختياري، وتصله تنبيهات المشروع. إن لم يُحدَّد ذهبت التنبيهات إلى من يملك صلاحية التعديل في الفرع.

### الحالات

`1` جارٍ، `2` معلّق، `3` مكتمل، `4` ملغى. اعرض خيارات `allowedStatuses` فقط.

- السبب إلزامي للتعليق والإلغاء وإعادة فتح مشروع مكتمل أو ملغى.
- الإكمال غير متاح ما دام في المشروع عقد لم ينتهِ أو كفالة محجوزة، والإلغاء يمنعه العقد وحده. **ولا يُكمَل مشروع ليس فيه عقد مستلم نهائياً أو مفسوخ** (منذ 2026-12-30)، بل يُلغى. عندها لا تظهر الحالة في `allowedStatuses`، فاعرض بجانبها العدد من `openContractsCount` و`heldGuaranteesCount` و`executedContractsCount` ليفهم المستخدم السبب.
- المكتمل والملغى مقفلان: لا تعديل ولا عقد ولا مرفق.

### ما يستحق الظهور في القائمة وأعلى الصفحة

- `isStale=true`: شارة «بلا تحديث»، مع `lastActivityAt`.
- `hasNewerStudyVersion=true`: الدراسة صار لها إصدار أحدث (`studyCurrentVersion`) من الذي فُتح عليه المشروع (`studyVersion`).
- `statusReason` و`statusChangedAt`: في التفاصيل فقط.

## 5. ملف الدراسة — `api/SupervisionProjects/Study/{id}`

كل المسارات بصلاحية `ViewSupervisionStudyFiles`، و`{id}` رقم **مشروع الإشراف** لا الدراسة. للقراءة فقط، بلا كلف ولا مراسلات.

| الطلب | الرد |
|---|---|
| `GET Study/{id}` | البيانات والمخططات وملفات الجدول الزمني وتقرير ضبط الجودة |
| `GET Study/{id}/DrawingFile/{attachmentId}?download=` | ملف مخطط (`attachmentId` = رقم الملف داخل `files`) |
| `GET Study/{id}/ScheduleFile?kind=1&download=` | الجدول الزمني: `1` PDF، `2` XML |
| `GET Study/{id}/Timeline` | الجدول التفاعلي، عندما يكون `hasTimeline=true` |
| `GET Study/{id}/QualityReport?download=` | تقرير ضبط الجودة، عندما يكون `qualityReport` غير فارغ |

- `drawings` بالشكل نفسه في صفحة الطباعة والأرشفة (`StudyArchiveDrawingDto`)، و`Timeline` بالشكل نفسه في مشروع الدراسة، فيُعاد استعمال مكوّن المخططات ومكوّن Gantt كما هما.
- `version` أكبر من `openedVersion` يعني أن الدراسة أُعيد فتحها بعد فتح المشروع. وما دام الإصدار الجديد قيد العمل يكون `deliveredAt` فارغاً، فاعرض تنبيهاً أعلى التبويب.
- للتحديث اللحظي في هذا التبويب راقب موضوع `studies` أيضاً بالمفتاح `StudyProject:{studyProjectId}`، لأن الملفات تتغير في فرع الدراسات.

## 6. جدول الكميات — `api/SupervisionBoqs`

| الطلب | الصلاحية |
|---|---|
| `GET ByProject/{projectId}` (النسخ بلا بنود، الأحدث أولاً) و`GET Get/{id}` (ببنودها) | `ViewSupervisionBoqs` |
| `GET Template` (قالب Excel، وهو نفسه لبنود العقد) | `ImportSupervisionBoq` أو إنشاء العقد أو تعديله |
| `POST Import/{projectId}?currency=1&dryRun=true` (حقل `file`) | `ImportSupervisionBoq` |
| `POST Create/{projectId}` `{currency, items: [{code, section, description, unit, quantity, estimatedUnitPrice}]}` | `ImportSupervisionBoq` |
| `GET Export/{id}?forPricing=false` | `ExportSupervisionBoq` |
| `DELETE Delete/{id}` | `DeleteSupervisionBoq` |

- **النسخة لا تُعدَّل.** كل استيراد أو إدخال يصنع نسخة جديدة (`versionNumber`) تصير هي المعمول بها (`isCurrent`)، والعقود القائمة تبقى على نسخها.
- **الاستيراد خطوتان:**
  1. معاينة `dryRun=true`: الرد `{total, valid, amount, rows: [{row, code, description, ok, message}]}`. السطر `ok=false` خطأ بالأحمر، و`ok=true` مع `message` تنبيه بالأصفر لا يمنع.
  2. حفظ `dryRun=false`، ويُفعَّل زره عندما يكون `valid = total`. سطر واحد فيه خطأ يوقف الملف كله، ولا يُحفظ شيء. بعد الحفظ يأتي `boqId` و`versionNumber`.
- **الملف:** ‎`.xlsx` حتى 5MB و5000 بند. الأعمدة: كود البند، الباب، وصف البند، الوحدة، الكمية، السعر الإفرادي. تُقرأ بأسمائها، و«الباب» و«السعر» اختياريان.
- **الأسعار التقديرية** لا تصل إلا لمن يملك `ViewSupervisionEstimatedPrices`. لغيره يكون `pricesHidden=true` والسعر فارغاً، فأخفِ العمود. ولا تعرض له «نسخة جديدة من بنود النسخة الحالية»، لأن الأسعار ليست عنده وستضيع في النسخة الجديدة.
- `contractedQuantity` لكل بند = ما أخذته العقود منه. المتبقي = `quantity - contractedQuantity`، والسالب تجاوز يُلوَّن.
- `forPricing=true` ينزّل الجدول بعمود سعر فارغ، ليملأه المقاول.
- كل تنزيل يُسجَّل في سجل التقارير.

## 7. العقود — `api/SupervisionContracts`

| الطلب | الصلاحية | الجسم |
|---|---|---|
| `GET GetAll` | `ViewSupervisionContracts` | `search`، `status`، `branchId`، `projectId`، `contractorId`، و`from`/`to` على تاريخ التوقيع |
| `GET Get/{id}` | `ViewSupervisionContracts` | البنود والتنبيهات هنا فقط، لا في القائمة |
| `POST Create` | `CreateSupervisionContract` | النموذج أدناه |
| `PUT Update/{id}` | `EditSupervisionContract` | النموذج نفسه (`canEdit`) |
| `POST ImportItems/{id}?dryRun=true` (حقل `file`) | `EditSupervisionContract` | كاستيراد جدول الكميات، ويحل محل بنود العقد كلها |
| `PUT Sign/{id}` | `SignSupervisionContract` | `{number, contractDate, rowVersion}` |
| `PUT Certify/{id}` | `SignSupervisionContract` | `{certifiedDate, rowVersion}` |
| `PUT ReturnToPreparation/{id}` | `SignSupervisionContract` | `{reason, rowVersion}` |
| `PUT Cancel/{id}` و`PUT Terminate/{id}` | `CloseSupervisionContract` | `{reason, rowVersion}` |
| `DELETE Delete/{id}` | `DeleteSupervisionContract` | قيد الإعداد وبلا كفالات ولا مرفقات (`canDelete`) |

### سير العقد

```
1 قيد الإعداد ──توقيع──▶ 2 موقّع بانتظار التصديق ──تصديق──▶ 3 مصدَّق بانتظار المباشرة
      ▲                              │                                  │
      └──────── إعادة إلى الإعداد بسبب (تمسح التاريخين) ─────────────────┘
إلغاء بسبب: من 1 و2 و3 ← 9 ملغى          فسخ بسبب: من 2 وما بعدها ← 8 مفسوخ
```

الحالات 4 إلى 7 (قيد التنفيذ، انتهت الأعمال، مستلم مؤقتاً، مستلم نهائياً) تأتي مع وثائق المراحل التالية. وعندما يصح الإلغاء والفسخ معاً يظهر الزران حسب `canCancel` و`canTerminate`.

### نموذج العقد

```json
{
  "projectId": 7,
  "contractorId": 4,
  "number": null,
  "title": "الأعمال الكهربائية",
  "scope": null,
  "currency": 1,
  "usdToSypRate": null,
  "value": null,
  "durationDays": 120,
  "terms": {
    "dailyPenaltyPercent": 1, "penaltyDoublesEveryDays": null, "penaltyCapPercent": 20, "maxDelayDays": null,
    "finalGuaranteePercent": 10, "retentionPercent": 15, "changeLimitPercent": 25, "warrantyMonths": 12
  },
  "paymentTerms": null,
  "items": [
    { "id": null, "boqItemId": 18, "quantity": 0.5, "unitPrice": 100 },
    { "id": null, "boqItemId": null, "code": "خ-1", "description": "بند خاص", "unit": "عدد", "quantity": 2, "unitPrice": 50 }
  ],
  "rowVersion": null
}
```

- **المقاول:** `GET SupervisionContractors/Options?search=` يعيد حتى 50 اسماً. من كان `isEligible=false` يُعرض معطّلاً مع `statusReason`، لأن الخادم يرفضه.
- **الشروط المالية:** املأ `terms` من `SupervisionSettings/Get`، ثم يعدّلها المستخدم لهذا العقد. إن لم تُرسل أُخذت من الإعدادات.
- **البنود اختيارية، ونوعان:**
  - من جدول الكميات: يُرسل `boqItemId` والكمية والسعر، والنص من الجدول. يُختار من النسخة المعمول بها (`currentBoqId`)، ومرة واحدة في العقد. قراءة الجدول تحتاج `ViewSupervisionBoqs`.
  - خاص بالعقد: `boqItemId` فارغ، ويُكتب الكود والوصف والوحدة.
- **عند التعديل أرسل كل البنود** بأرقامها `id`. البند الغائب يُحذف، والترتيب هو ترتيب القائمة.
- **القيمة:** `value: null` تعني مجموع البنود. وإن كُتبت قيمة بقيت كما هي، مع تنبيه عند اختلافها عن المجموع. من دون بنود تصير القيمة إلزامية.
- **سعر الصرف** يُكتب ويُعدَّل بعد التوقيع أيضاً (منذ 2026-12-30): `PUT ExchangeRate/{id}` `{usdToSypRate, rowVersion}` حسب `canSetExchangeRate`.
- **رقم العقد** اختياري في الإعداد وإلزامي عند التوقيع، ولا يتكرر في النظام كله.
- **`warnings`:** جمل عربية جاهزة تُعرض أعلى صفحة العقد. تنبّه ولا تمنع (تجاوز كمية الجدول، نقص التأمين النهائي، وثيقة مقاول منتهية…).
- في بند مربوط بالجدول: `boqQuantity` كمية الجدول، و`otherContractsQuantity` ما أخذته العقود الأخرى منه.
- `finalGuaranteeRequired` و`finalGuaranteeHeld`: المطلوب والمحجوز من التأمين النهائي بعملة العقد. وعند `finalGuaranteeExempt=true` اكتب «معفى».

## 8. الكفالات — `api/SupervisionGuarantees`

| الطلب | الصلاحية | الجسم |
|---|---|---|
| `GET GetAll` و`GET Get/{id}` | `ViewSupervisionGuarantees` | `search`، `status`، `kind`، `branchId`، `projectId`، `contractId`، `expiringWithinDays` |
| `POST Create` | `CreateSupervisionGuarantee` | `{contractId, kind, form, number, bankName, amount, currency, issueDate, expiryDate}` |
| `PUT Update/{id}` | `EditSupervisionGuarantee` | النموذج نفسه مع `rowVersion`، ومنه التمديد |
| `PUT Decide/{id}` | `DecideSupervisionGuarantee` | `{status, date, reason, rowVersion}` |
| `DELETE Delete/{id}` | `DeleteSupervisionGuarantee` | المحجوزة وبلا مرفقات |

- **الشكل:** `1` كفالة مصرفية و`2` شيك مصدق يلزمهما اسم المصرف. `3` نقدي. `4` إعفاء، ومبلغه صفر.
- **القرار:** `2` إفراج (التاريخ إلزامي والسبب اختياري)، `3` مصادرة (التاريخ والسبب إلزاميان)، `1` تراجع عن القرار (السبب إلزامي وبلا تاريخ). الخيارات من `allowedStatuses`.
- **الانتهاء:** `daysToExpiry` سالب يعني منتهية، و`expiringSoon` يعني ضمن مدة التنبيه. فلتر `expiringWithinDays=30` يعيد المحجوزة التي تنتهي خلالها والمنتهية، الأقرب أولاً، فيصلح تبويباً سريعاً «قرب الانتهاء».
- تُضاف الكفالة إلى عقد لم ينتهِ (`canAddGuarantee`). ويبقى التمديد والقرار ممكنين بعد انتهاء العقد.

## 9. المقاولون — `api/SupervisionContractors`

سجل واحد لكل الأفرع: مقاول أو استشاري أو مزوّد.

| الطلب | الصلاحية | الجسم |
|---|---|---|
| `GET GetAll?search&kind&status` و`GET Get/{id}` | `ViewSupervisionContractors` | |
| `GET Options?search=` | المقاولون أو إنشاء العقد أو تعديله | للاختيار في نموذج العقد |
| `POST Create` و`PUT Update/{id}` | `CreateSupervisionContractor` / `EditSupervisionContractor` | `{kind, name, companyName, nationalId, phone, address, specialty, commercialRegister, commercialRegisterExpiry, unionMembership, unionMembershipExpiry, financialCapacityUsd, notes, rowVersion}` |
| `PUT Status/{id}` | `ChangeSupervisionContractorStatus` | `{status, reason, decisionNumber, decisionDate, until, rowVersion}` |
| `DELETE Delete/{id}` | `DeleteSupervisionContractor` | من لا عقد له |

- الإلزامي: النوع والاسم. الرقم الوطني ورقم السجل التجاري لا يتكرران. الهاتف بقواعد `core/utils/phone.ts`.
- **الإيقاف (`2`) والحرمان (`3`):** السبب إلزامي، والقرار والمدة اختياريان. `until` آخر يوم في المدة، وفارغ يعني «حتى إشعار آخر». إعادة التفعيل (`1`) بلا سبب.
- **اعتمد على `isEligible` لا على `status`:** من انتهت مدته تبقى حالته «موقوف»، ويصير مؤهلاً تلقائياً.
- صفحة المقاول: بياناته، وعقوده من `SupervisionContracts/GetAll?contractorId=` (عقود فرعك فقط، أما `contractsCount` فلكل الأفرع)، ومرفقاته، وسجله من `SupervisionActivityLogs/ByContractor/{id}`.

## 10. الإعدادات والأفرع التنفيذية

**`api/SupervisionSettings`** — `GET Get?branchId=` و`PUT Update` (بصلاحية `EditSupervisionSettings`):

```json
{
  "branchId": null,
  "terms": { "dailyPenaltyPercent": 1, "penaltyDoublesEveryDays": null, "penaltyCapPercent": 20, "maxDelayDays": null,
             "finalGuaranteePercent": 10, "retentionPercent": 15, "changeLimitPercent": 25, "warrantyMonths": 12 },
  "staleProjectDays": 30,
  "visitEntryDays": 3,
  "guaranteeFirstAlertDays": 30,
  "guaranteeSecondAlertDays": 15,
  "rowVersion": null
}
```

- `isSaved=false` يعني أن القيم افتراضية ولم يحفظها أحد بعد. اعرض: «قيم مبدئية — راجعها واحفظها».
- تُنسخ إلى العقود الجديدة فقط. التعديل لا يغيّر عقداً قائماً، فاذكر ذلك تحت النموذج.
- `visitEntryDays` مهلة إدخال نتائج الزيارة (أثره منذ المرحلة 2).

**`api/SupervisionExecutingBranches`** — `GetAll?branchId&activeOnly`، `Create`، `Update/{id}`، `Delete/{id}`. الجسم `{branchId, name, isActive, rowVersion}`. صفحة `CrudPage` عادية. الفرع المستعمل في مشروع لا يُحذف، ويُعطَّل فيختفي من قائمة الاختيار.

## 11. المرفقات — `api/SupervisionAttachments`

مكوّن واحد لأربعة سجلات: `ownerType` = `1` مشروع، `2` عقد، `3` مقاول، `4` كفالة.

| الطلب | ملاحظات |
|---|---|
| `GET ByOwner?ownerType&ownerId` | بصلاحية عرض صاحب المرفق |
| `POST Upload?ownerType&ownerId&kind&caption` | multipart، حقل `file`، ملف واحد في كل طلب |
| `PUT Update/{id}` | `{kind, caption}` |
| `GET Get/{id}?download=` | بلا `download` للمعاينة (`previewable`) |
| `DELETE Delete/{id}` | |

- الرفع مثل مرفقات الدراسات: متدفق وبلا حد للحجم، فاعرض نسبة التقدم. الحد 100 ملف لكل سجل.
- الرفع والحذف بصلاحية تعديل صاحب المرفق. اعرض زر الرفع حسب `canEdit` في المشروع والمقاول، و`canAttach` في العقد والكفالة.
- المسموح: صور، PDF، Office، DWG/DXF، نصوص، مضغوطات، ملفات خرائط، صوت وفيديو. صور HEIC من هواتف آيفون تُقبل منذ المرحلة 2، وللتنزيل فقط (`previewable=false`).
- `kind`: `1` صورة الوثيقة الموقّعة، `2` صورة ميدانية، `3` كتاب، `4` ملف آخر.

## 12. سجل النشاط — `api/SupervisionActivityLogs`

`GET ByProject/{id}` و`GET ByContractor/{id}` و`GET ByDocument/{id}` (منذ 2026-12-30، ويلزم معه حق عرض الوثيقة)، بترقيم (الافتراضي 50). كل سطر: من، متى، `title`، و`details`.

`details` قد يكون عدة أسطر بصيغة «الحقل: القديم ← الجديد»، فاعرضه بـ `white-space: pre-line`.

## 13. الإشعارات والخريطة

حدّد الصفحة من **`relatedEntityType`** لا من `type`، لأن النوع الأول له وجهتان:

| `type` | متى | `relatedEntityType` | الوجهة |
|---|---|---|---|
| `SupervisionStudyReady` | سُلّمت دراسة | `SupervisionReadyStudies` (الرقم = `studyProjectId`) | `/supervision/ready` |
| `SupervisionStudyReady` | أُعيد فتح دراسة مشروع قائم، أو اكتمل إصدارها الجديد | `SupervisionProject` | صفحة المشروع |
| `SupervisionProjectAssigned` | كُلّفت بمتابعة مشروع | `SupervisionProject` | صفحة المشروع |
| `SupervisionGuaranteeExpiring` | كفالة تنتهي قريباً أو انتهت | `SupervisionProject` | صفحة المشروع |
| `SupervisionProjectStale` | مشروع بلا تحديث منذ مدة الإعدادات | `SupervisionProject` | صفحة المشروع |

- **الخريطة:** طبقة تلقائية «مشاريع الإشراف» (`kind = supervision`) تظهر وحدها كطبقة الدراسات، بلا عمل في الواجهة. المشروع بلا موقع لا يظهر فيها، والملغى مخفي.
- **صفحة الموقع:** بطاقة «مشاريع الإشراف» لمن يملك `ViewSupervisionProjects`، من `SupervisionProjects/GetAll?siteId=`. قراءة الموقع نفسه صارت متاحة له.

## 14. صفحة الأدوار

قسم جديد «الإشراف الهندسي» فيه 35 صلاحية، وأوصافها العربية من الخادم. عند أول تشغيل تُعطى لـ SuperAdmin وحده.

| المجموعة | الصلاحيات |
|---|---|
| الدراسات المسلَّمة | `ViewStudiesReadyForExecution`، `ViewSupervisionStudyFiles` |
| المشاريع | `ViewSupervisionProjects`، `CreateSupervisionProject`، `EditSupervisionProject`، `DeleteSupervisionProject`، `ChangeSupervisionProjectStatus` |
| جداول الكميات | `ViewSupervisionBoqs`، `ViewSupervisionEstimatedPrices`، `ImportSupervisionBoq`، `DeleteSupervisionBoq`، `ExportSupervisionBoq` |
| العقود | `ViewSupervisionContracts`، `CreateSupervisionContract`، `EditSupervisionContract`، `DeleteSupervisionContract`، `SignSupervisionContract`، `CloseSupervisionContract` |
| الكفالات | `ViewSupervisionGuarantees`، `CreateSupervisionGuarantee`، `EditSupervisionGuarantee`، `DeleteSupervisionGuarantee`، `DecideSupervisionGuarantee` |
| المقاولون | `ViewSupervisionContractors`، `CreateSupervisionContractor`، `EditSupervisionContractor`، `DeleteSupervisionContractor`، `ChangeSupervisionContractorStatus` |
| الإعدادات والأفرع التنفيذية | `ViewSupervisionSettings`، `EditSupervisionSettings`، `ViewSupervisionExecutingBranches`، `CreateSupervisionExecutingBranch`، `EditSupervisionExecutingBranch`، `DeleteSupervisionExecutingBranch` |
| السجل | `ViewSupervisionActivityLog` |

صلاحية العملية لا تفتح الصفحة وحدها: من يُنشئ عقداً مثلاً يحتاج `ViewSupervisionContracts` معها.

## 15. ما ليس في هذه المرحلة

- وثائق الموقع (أمر المباشرة وغيره)، الزيارات والملاحظات، الكميات المنفذة، الكشوف والمخالصات، أوامر التغيير، الغرامات: المرحلة 2.
- الاستلام المؤقت والنهائي والضمان: المرحلة 3.
- المناقصات والعروض: المرحلة 4.
- تقارير الإشراف في مركز التقارير وصفحات الطباعة: مع مراحلها.

قد يُضاف حقل أو حقلان إلى العقد وجدول الكميات عند وصول نماذج الفرع، ولن يتغير ما هو مذكور هنا.
