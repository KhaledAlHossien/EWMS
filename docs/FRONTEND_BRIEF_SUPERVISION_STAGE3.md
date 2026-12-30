# موجز للواجهة: فرع الإشراف الهندسي — المرحلة 3: الاستلام (2026-12-27)

التعديل في الخادم فقط، وفوق المرحلتين 1 و2 (`docs/FRONTEND_BRIEF_SUPERVISION_STAGE1.md` و`docs/FRONTEND_BRIEF_SUPERVISION_STAGE2.md`). اسم الـ migration هو `Engineering_Supervision_Stage3`. لا تغيير يكسر صفحات المرحلتين السابقتين، وما زاد عليها مجموع في القسم 14.

## 1. ماذا تفعل هذه المرحلة

تبدأ بعد أرشفة كتاب انتهاء الأعمال، وتنتهي بالاستلام النهائي وتقييم المقاول. الرقم بين قوسين هو `kind` الوثيقة:

```
انتهت أعمال العقد
      │
      ├── قرار لجنة الاستلام المؤقت (40)
      ├── تقرير الجودة (41)، الحصر الفعلي (42)، مطابقة الكشوف (43)، مطابقة المواد (44)
      ├── كتاب غرامة التأخير إن تأخر العقد (23)
      ▼
محضر الاستلام المؤقت (45)   ──▶ العقد «مستلم مؤقتاً»، وتبدأ مدة الضمان
      ▼
قرار لجنة الاستلام النهائي (47)
      ▼
محضر الاستلام النهائي (48)  ──▶ العقد «مستلم نهائياً»

في أي وقت بعد المباشرة: تسليم أعمال للاستثمار (46)، تقييم المقاول (24)
```

**الجديد كلياً هو التوقيع الإلكتروني.** هذه الوثائق تصدر من الإدارة نفسها، فتُوقَّع في النظام. أما الورق الوارد من الفرع التنفيذي (المرحلة 2) فبقي كما هو: صورة وأرشفة.

## 2. الصفحات المقترحة

| الصفحة | المسار المقترح | تظهر لمن يملك |
|---|---|---|
| بانتظار توقيعي | `/supervision/approvals` | أي صلاحية تبدأ بـ `SignSupervisionAs` |
| تقارير الجودة | `/supervision/quality-reports` و`/:id` | `ViewSupervisionQualityReports` |
| مطابقة الكشوف | `/supervision/price-matches` و`/:id` | `ViewSupervisionPriceMatches` |
| محاضر الاستلام | `/supervision/acceptances` و`/:id` | `ViewSupervisionAcceptances` |
| التسليم للاستثمار | `/supervision/investment-handovers` و`/:id` | `ViewSupervisionAcceptances` |
| غرامات التأخير | `/supervision/penalties` و`/:id` | `ViewSupervisionPenalties` |
| تقييم المقاولين | `/supervision/evaluations` و`/:id` | `ViewSupervisionEvaluations` |
| الطباعة | `/supervision/print/:id` خارج الـ layout | من يرى الوثيقة |

- الحصر الفعلي (42) في صفحة حصر الكميات الموجودة، ومطابقة مواد الاستلام (44) في صفحة مطابقة المواد، وقرارا اللجنتين (40 و47) في صفحة الوثائق.
- **تبويب «الاستلام» في صفحة العقد هو المدخل الأهم** (القسم 5).
- **من يوقّع قد لا يملك صلاحية عرض.** رئيس قسم المالية مثلاً يفتح المحضر الذي ينتظر توقيعه وهو لا يملك `ViewSupervisionAcceptances`. فاسمح بصفحات التفاصيل والطباعة لمن يملك صلاحية العرض **أو** أي `SignSupervisionAs…`، والخادم يقرر (403). هذا يشمل صفحات الأنواع كلها ومنها الوثائق والحصر والمواد.

### أي صفحة لأي نوع

يلزم في «بانتظار توقيعي» والإشعارات وقائمة الوثائق:

| `kind` | الصفحة | API |
|---|---|---|
| 40، 47 وبقية الأنواع العامة | الوثائق | `SupervisionDocuments` |
| 4 | الزيارات | `SupervisionVisits` |
| 5، 42 | حصر الكميات | `SupervisionQuantityReports` |
| 7، 44 | مطابقة المواد | `SupervisionMaterialReports` |
| 41 | تقارير الجودة | `SupervisionQualityReports` |
| 43 | مطابقة الكشوف | `SupervisionPriceMatches` |
| 45، 48 | محاضر الاستلام | `SupervisionAcceptances` |
| 46 | التسليم للاستثمار | `SupervisionInvestmentHandovers` |
| 23 | غرامات التأخير | `SupervisionPenalties` |
| 24 | تقييم المقاولين | `SupervisionEvaluations` |

## 3. دورة الوثيقة الموقّعة

`document` هو الرأس الموحّد نفسه من المرحلة 2، وزادت فيه حقول التوقيع. **`isElectronic=true`** يعني أنها من هذه المرحلة.

| الحالة `status` | ما يحدث |
|---|---|
| `1` مسودة | تُعدَّل وتُحذف وتُرسل للتوقيع |
| `2` بانتظار التواقيع | مقفلة. يقرر الموقّعون بالترتيب، أو يسحبها من أعدّها بسبب فتعود مسودة وتُمحى تواقيعها |
| `3` مؤرشفة | اكتملت تواقيعها (وصورتها إن لزمت). مقفلة، وظهر أثرها على العقد |
| `4` مرفوضة | رفضها أحد الموقّعين، والسبب في `statusReason`. تُعدَّل وتُحذف وتُرسل من جديد، فيوقّعها الجميع من الأول |

### الأزرار

| الزر | العَلَم | الطلب |
|---|---|---|
| إرسال للتوقيع | `canSubmit` | `PUT SupervisionDocuments/Submit/{id}` `{rowVersion}` |
| توقيع | `signatures[].canDecide` | `PUT SupervisionApprovals/Decide/{signatures[].id}` |
| سحب من التوقيع، أو إعادة المؤرشفة إلى مسودة | `canReturnToDraft` | `PUT SupervisionDocuments/ReturnToDraft/{id}` `{reason, rowVersion}` |
| أرشفة | `canArchive` | `PUT SupervisionDocuments/Archive/{id}` `{rowVersion}` |
| تعديل، حذف، رفع ملف | `canEdit`، `canDelete`، `canAttach` | كما في المرحلة 2، والمرفوضة مثل المسودة |

- المسارات الأربعة الأولى لكل الأنواع، وردّها رأس الوثيقة وحده. أعد تحميل الصفحة بعدها.
- **`submitBlockedReason`:** ما ينقص الوثيقة لتُرسل. اعرضها بجانب زر معطّل. ومثلها `archiveBlockedReason`.
- **الإرسال من صفحة التفاصيل فقط.** في القوائم لا يُفحص اكتمال المحتوى، فقد يأتي `canSubmit=true` لوثيقة ناقصة.
- **الأرشفة تتم وحدها بآخر توقيع.** زر «أرشفة» يظهر في حالة واحدة: اكتملت التواقيع وكانت تنتظر الصورة الورقية، ثم رُفعت.
- اسم زر `canReturnToDraft`: «سحب من التوقيع» إن كانت الحالة `2`، و«إعادة إلى مسودة» إن كانت `3`. الإعادة تلغي أثر الوثيقة على العقد، فاطلب تأكيداً. وتُمنع إن قامت عليها وثيقة بعدها، والرسالة تسمّيها.

### من يوقّع، وبأي ترتيب

| `kind` | الوثيقة | الخطوات |
|---|---|---|
| 40، 47 | قرارا لجنتي الاستلام | رئيس الفرع |
| 41 | تقرير الجودة | أعضاء لجنته ← رئيس الفرع |
| 42 | الحصر الفعلي | أعضاء لجنته ← المساحة والكميات ← رئيس الفرع |
| 43، 44 | مطابقة الكشوف، مطابقة المواد | التسعير والمقاييس ← رئيس الفرع |
| 23 | كتاب الغرامة | العقود ← رئيس الفرع |
| 45 | محضر الاستلام المؤقت | أعضاء لجنته ← **مخالصات الأقسام السبعة** بأي ترتيب ← رئيس الفرع |
| 48 | محضر الاستلام النهائي | أعضاء لجنته |
| 46، 24 | تسليم للاستثمار، تقييم المقاول | رئيس الفرع |

لا تكتب هذا الجدول في الواجهة، فالخادم يعيده في **`signatures`** (في التفاصيل، بعد الإرسال):

| الحقل | المعنى |
|---|---|
| `step` | رقم الخطوة. تواقيع الخطوة الواحدة بأي ترتيب، والخطوة التالية تنتظرها كلها |
| `capacity` | بأي صفة: «رئيس الفرع»، «المالية»، «رئيس اللجنة» |
| `signerName`، `jobTitle`، `decidedAt`، `note` | من وقّع ومتى وملاحظته |
| `decision` | `1` بانتظار، `2` موافق، `3` موافق بملاحظات، `4` مرفوض |
| `isClearance`، `deductionAmount` | مخالصة قسم، والحسم الذي كتبه بعملة العقد |
| `holders` | لتوقيع **المنصب** الذي جاء دوره: أسماء من يستطيع توقيعه. **قائمة فارغة تعني أن لا أحد يملك الصلاحية**: اكتب «لا موظف يملك صلاحية هذا التوقيع». و`null` لغير ذلك (عضو اللجنة اسمه في `signerName`) |
| `canDecide` | جاء دوره وهو توقيعي. قد يكون للمستخدم أكثر من توقيع في الوثيقة |

في الرأس أيضاً: `signaturesCount` و`signedCount` لشريط التقدم («3 من 11»)، و`submittedAt`.

### نموذج التوقيع

```json
{ "decision": 3, "note": "بقي تسليم مفاتيح غرفة المضخات", "deductionAmount": 250.5 }
```

- الملاحظة إلزامية مع `3` و`4`.
- `deductionAmount` يظهر مع `isClearance=true` وحده، وهو اختياري.
- يُحفظ توقيع المستخدم المرفوع في صفحته الشخصية كما هو لحظة القرار. من لم يرفع توقيعاً يستطيع أن يقرر، ويبقى مربعه فارغاً في الطباعة، فيحسن تنبيهه قبل القرار. و`hasSignature` في كل سطر يقول هل حُفظت صورته.

### من يوقّع على الورق

عضو لجنة من خارج النظام، أو موظف لا يملك `SignSupervisionAsMember`، لا يظهر في `signatures`. يُعدّ في **`paperSigners`**، وعندها يصير `needsScan=true`: تُطبع الوثيقة وتُوقَّع على الورق وتُرفع صورتها (`kind=1` في المرفقات).

محضر الاستلام المؤقت (45) والتسليم للاستثمار (46) يحتاجان الصورة دائماً، لأن فيهما طرفاً بلا حساب: المقاول ومندوب الجهة المالكة، أو المسلّم والمستلم.

في `members` لكل عضو `signsElectronically`: `true` يوقّع في النظام، `false` على الورق، و`null` للجنة لا توقّع في النظام (لجنة التنفيذ).

## 4. «بانتظار توقيعي» — `api/SupervisionApprovals`

`GET Pending?page&pageSize`: التواقيع التي جاء دورها وهي للمستخدم، بمناصبه وعضويته في اللجان، الأقدم انتظاراً أولاً.

- لكل صف: `capacity`، `documentKindName`، `documentNumber`، المشروع والعقد والمقاول، `waitingSince`، `waitingDays`، `isClearance`.
- النقر يفتح صفحة النوع بحسب `documentKind` بالرقم `documentId`. ويمكن التوقيع من القائمة مباشرة بالرقم `id`.
- `totalCount` يصلح شارة على رابط الصفحة في القائمة الجانبية.
- الوثيقة نفسها قد تأتي في صفّين إن كان للمستخدم منصبان.

## 5. تبويب «الاستلام» في صفحة العقد

`GET SupervisionAcceptances/Progress/{contractId}`، لمن يملك `ViewSupervisionContracts` أو أي صلاحية عرض أو إضافة للوثائق أو الكميات أو المواد أو وثائق الاستلام أو أي صلاحية توقيع (القائمة كاملة في `docs/FRONTEND_BRIEF_SUPERVISION_2026-12-30.md`، البند 4). اعرضه من الحالة `5` «انتهت الأعمال» فما بعدها.

`steps` اثنتا عشرة خطوة بترتيبها من كتاب انتهاء الأعمال إلى تقييم المقاول، ولكل خطوة:

| الحقل | المعنى |
|---|---|
| `kind`، `kindName`، `paperCode` | نوع الوثيقة ورمز نموذجها |
| `done` | تمّت: ✓ |
| `documentId`، `number` | الوثيقة التي أتمّت الخطوة، وإلا آخر وثيقة منها. رابط إلى صفحتها. **تأتي `null` لمن لا يملك عرض نوعها**، ومعها `statusName` فيعرف أين وصلت |
| `documentsCount` | عددها. إن زاد على واحد فاربط بقائمة النوع مع `contractId` |
| `signedCount`، `signaturesCount` | تقدّم تواقيعها |
| `canCreate` | زر «إضافة» |
| `blockedReason` | لماذا لا تُضاف الآن. نص رمادي تحت الخطوة. وهو نص الرفض نفسه لو حاول الإضافة. `null` مع `canCreate=false` تعني أن المستخدم لا يملك صلاحية الإضافة |

`openFindings` ملاحظات العقد المفتوحة: تمنع إرسال مطابقة الكشوف ومحضر الاستلام النهائي للتوقيع، فاعرضها تنبيهاً أعلى التبويب مع رابط إلى الملاحظات.

الترتيب إرشادي: غياب تقرير الجودة أو الحصر أو إحدى المطابقتين **ينبّه** في محضر الاستلام المؤقت ولا يمنعه.

## 6. قرارا لجنتي الاستلام (40 و47) — `api/SupervisionDocuments`

النموذج نفسه من المرحلة 2 مع `kind` و`contractId` (إلزامي) و`members`.

- `members`: رئيس واحد (`role=1`) والباقي أعضاء (`role=2`). هم أنفسهم من يوقّع محضر الاستلام، فاختر الموظفين بـ `userId` ما أمكن.
- **أرسل `members` كاملة في كل تعديل.** في هذين النوعين لا يُقبل `null`.
- أخفِ حقل المصدر وأرسل `source: 1` (إلزامي في النموذج، والمصدر هنا الإدارة دائماً). و`people` تُهمل.
- 40 لعقد انتهت أعماله، و47 لعقد مستلم مؤقتاً.
- تعديل اللجنة بعد اعتمادها: يُعاد القرار إلى مسودة بسبب ثم يُرسل من جديد. يُمنع ذلك إن كان محضرها بانتظار التواقيع أو مؤرشفاً.

## 7. تقرير لجنة الجودة (41) — `api/SupervisionQualityReports`

| الطلب | الصلاحية |
|---|---|
| `GET GetAll` | `ViewSupervisionQualityReports` |
| `GET Get/{id}` | العرض، أو من ينتظر توقيعه |
| `POST Create`، `PUT Update/{id}`، `DELETE Delete/{id}` | `Create/Edit/DeleteSupervisionQualityReport` |

وهذا نمط بقية الأنواع في هذه المرحلة. فلاتر القوائم كلها كما في الوثائق: `search`، `branchId`، `projectId`، `contractId`، `kind`، `status`، `from`/`to`.

```json
{
  "contractId": 12,
  "paperNumber": null,
  "documentDate": "2026-12-27",
  "visitedAt": "2026-12-26T09:00:00",
  "checkedReferences": [1, 2, 4],
  "recommendations": "استكمال عزل السطح قبل الاستلام",
  "summary": null,
  "members": [ { "userId": 61, "role": 1, "jobTitle": "رئيس لجنة الجودة" }, { "userId": 62, "role": 2 } ],
  "checks": [
    { "contractItemId": 501, "subject": "خرسانة الأعمدة", "reference": "محضر مخبر 12", "result": 2, "findingIndex": null, "findingId": null },
    { "contractItemId": null, "subject": "عزل السطح", "reference": null, "result": 4, "findingIndex": 0 }
  ],
  "findings": [
    { "id": null, "contractItemId": null, "description": "عزل السطح غير مكتمل", "location": "السطح", "priority": 1,
      "correctiveAction": "استكمال الطبقة الثانية", "responsibleParty": "المقاول", "dueDate": "2027-01-10" }
  ],
  "followUps": [ { "findingId": 88, "result": 1, "treatment": "أُعيد الدهان", "evidence": "كشف اللجنة وصور", "dueDate": null } ],
  "rowVersion": null
}
```

- **جداوله الثلاثة هي جداول نتائج الزيارة نفسها** (المرحلة 2، القسم 5)، فاستعمل المكوّنات نفسها: `null` بلا تغيير، والقائمة المرسلة تحل محل القديمة، وأعد إرسال كل ملاحظة بـ`id`.
- **نتيجة الفحص هنا أربع قيم مختلفة:** `1` مطابق، `2` مطابق مع ملاحظات، `3` غير مطابق جزئياً، `4` عدم مطابقة جسيمة أو حرجة. خذها من `Enums.qualityCheckResult` لا من `checkResult`.
- `checkedReferences`: `1` العقد وملحقاته، `2` المخططات والمواصفات، `4` جدول الكميات، `8` اعتمادات المواد. حقل عادي يُرسل كاملاً كل مرة.
- الملاحظات تُفتح على العقد فور الحفظ، وتظهر في صفحة الملاحظات كملاحظات الزيارات.
- `pendingFindings` (للمسودة) ملاحظات العقد التي لم يتابعها التقرير.
- الصور كالزيارة: `kind=2` مع `findingId`.
- الأعداد في القائمة: `conformingCount`، `conformingWithNotesCount`، `nonConformingCount`، `severeCount`، `findingsCount`، `closedFindingsCount`.

## 8. الحصر الفعلي (42) ومطابقة مواد الاستلام (44)

المسارات نفسها من المرحلة 2، والجديد هو `kind` في الإضافة (إن غاب فالنوع القديم). في النوعين الجديدين أخفِ حقل المصدر وأرسل `source: 1`. القوائم تعيد النوعين معاً، و`kind=42` أو `kind=44` يفصلهما.

**الحصر الفعلي** — `SupervisionQuantityReports/Create` مع `"kind": 42`:

- كمية واحدة لكل بند: **`surveyQuantity`** قياس فريق المساحة، وهو المعتمد. ومعها `contractorQuantity` للمقارنة. أخفِ عمودي فريقي التنفيذ والإشراف.
- `members` بدل `people`: أعضاء لجنة الحصر برئيسها، وهم من يوقّعونه.
- هو نهائي وتراكمي دائماً، فأخفِ خياري `isFinal` و`isCumulative`.
- القالب والاستيراد من المسارين نفسيهما، بعمود «كمية فريق المساحة».
- بعد أرشفته تصير كمياته هي المنفَّذ المعتمد في ملخص العقد.

**مطابقة مواد الاستلام** — `SupervisionMaterialReports/Create` مع `"kind": 44`: النموذج نفسه بلا `people`. إن لم يسحب المقاول مواد فاترك البنود فارغة واكتب ذلك في `summary`.

## 9. مطابقة الكشوف (43) — `api/SupervisionPriceMatches`

تقارن ما صُرف للمقاول في كشوفه بما ثبت ميدانياً، ومنها ما يُحسم منه أو يُضاف له.

```json
{
  "contractId": 12,
  "paperNumber": null,
  "documentDate": "2026-12-27",
  "quantityReportId": null,
  "statementsCount": 4,
  "finalStatementNumber": "4/ن",
  "finalStatementDate": "2026-12-20",
  "lines": [ { "contractItemId": 501, "statementsQuantity": 120, "note": null } ],
  "summary": null,
  "rowVersion": null
}
```

- **المستخدم يكتب كمية الكشوف وحدها.** الكمية المعتمدة والسعر يأتيان من الخادم.
- `quantityReportId` تقرير الكميات المعتمد، وقائمته من `SupervisionQuantityReports/Pick/{contractId}`. اتركه `null` فيختار الخادم آخر حصر فعلي مؤرشف، وإلا آخر محضر حصر.
- **شاشة الإدخال:** `Get/{id}?allItems=true` يعيد كل بنود العقد، وما ليس في المطابقة منها `id=0`.
- في كل سطر: `statementsQuantity`، `approvedQuantity`، `difference` (المعتمدة − الكشوف، **السالب يُحسم من المقاول**)، `unitPrice`، `differenceValue`.
- الخلاصة: `approvedTotal`، `statementsTotal`، `toDeduct` المتوجب حسمه، `toAdd` المتوجب إضافته، `net` الصافي.
- في المسودة تتبع الكميات والأسعار مصدرها، وتُجمَّد عند الإرسال للتوقيع. اكتب ذلك في الشاشة.
- الاستيراد كالحصر: `Template/{id}` ثم `ImportLines/{id}?dryRun=`. و`amount` في الرد قيمة الكشوف بأسعار العقد.
- لا تُرسل للتوقيع وعلى العقد ملاحظات مفتوحة.

## 10. غرامة التأخير (23) — `api/SupervisionPenalties`

```json
{
  "contractId": 12,
  "paperNumber": null,
  "documentDate": "2026-12-27",
  "statementsTotal": null,
  "delayTo": null,
  "summary": null,
  "rowVersion": null
}
```

- **النظام يحسب كل شيء.** المستخدم يكتب مجموع الكشوف النهائية إن عُرف. **الأيام المبررة من أوامر التغيير المعتمدة** لا تُكتب هنا (منذ 2026-12-30).
- **حساب حي أثناء الكتابة:** `GET Calculate?contractId=&statementsTotal=&delayTo=` بلا حفظ (لمن يضيف أو يعدّل). العقد الذي لم يتأخر يردّ 400 برسالة، فاعرضها مكان الحساب.
- `delayTo` لعقد **مفسوخ** لم يُسجَّل انتهاء أعماله. أخفِه في غير ذلك.

| الحقل | المعنى |
|---|---|
| `delayFrom`، `delayTo` | من نهاية المدة العقدية إلى الانتهاء الفعلي |
| `calendarDays` − `fridayDays` − `justifiedDays` = `effectiveDays` | أيام التأخير المحسوبة |
| `dailyPercent`، `doublesEveryDays`، `capPercent` | شروط العقد: النسبة اليومية، ومضاعفتها كل كم يوم (قد تكون `null`)، والسقف |
| `appliedPercent`، `isCapped` | النسبة المطبَّقة، وهل بلغت السقف |
| `baseAmount` | الأكبر بين `contractValue` و`statementsTotal` |
| `amount`، `currencyName` | الغرامة |

كتاب واحد لكل عقد. أرقامه تُجمَّد عند الإرسال للتوقيع.

## 11. محضرا الاستلام (45 و48) — `api/SupervisionAcceptances`

```json
{
  "kind": 45,
  "contractId": 12,
  "paperNumber": null,
  "documentDate": "2026-12-27",
  "committeeDocumentId": null,
  "inspectionDate": "2026-12-26",
  "result": 2,
  "committeeNotes": "تُستكمل أعمال العزل خلال شهر",
  "warrantyStart": null,
  "warrantyEnd": null,
  "contractorSignerName": "ممثل المقاول",
  "ownerDelegateName": "مندوب الجهة المالكة",
  "claimNumber": null,
  "claimDate": null,
  "summary": null,
  "rowVersion": null
}
```

- **القرار `result`:** `1` مقبول، `2` مقبول بملاحظات، `3` مرفوض. مع `2` و`3` تلزم `committeeNotes`.
- **`committeeDocumentId`** قائمته من `SupervisionAcceptances/Committees/{contractId}?kind=45|48`. اتركه `null` فيأخذ الخادم قرار اللجنة. المحضر يُضاف بعد القرار، ويُرسل للتوقيع بعد اعتماد القرار.
- **حقول المؤقت وحده:** الضمان، المقاول، مندوب المالك. إن تُرك الضمان فارغاً بدأ من يوم الكشف ولمدة الضمان في العقد (`warrantyMonths`).
- **حقول النهائي وحده:** `claimNumber` و`claimDate` كتاب مطالبة المقاول.
- **الأثر عند الأرشفة:** المقبول ينقل العقد إلى `6` «مستلم مؤقتاً» ويثبّت ضمانه، أو إلى `7` «مستلم نهائياً». **والمرفوض يُؤرشف بلا أثر**، ويُضاف بعده محضر جديد.
- **مخالصات الأقسام السبعة** هي `signatures` التي فيها `isClearance=true`. اعرضها جدولاً كما في الورقة: القسم، رئيسه، الملاحظة، الحسم، التوقيع. ومجموعها `deductionsTotal`.
- `warnings` في المؤقت: التقارير الناقصة، الملاحظات المفتوحة، تأخر بلا كتاب غرامة. وفي النهائي: الكشف قبل انتهاء الضمان، ووثائق لم تُؤرشف.
- النهائي المقبول لا يُرسل للتوقيع وعلى العقد ملاحظات مفتوحة.

## 12. التسليم للاستثمار (46) وتقييم المقاول (24)

**`api/SupervisionInvestmentHandovers`** — `isFinal` (نهائي أو مرحلي)، `works` الأعمال المسلَّمة كل عمل في سطر (إلزامي)، `condition`، و`delivererName`/`delivererTitle` و`receiverName`/`receiverTitle`. يجوز أكثر من محضر للعقد.

**`api/SupervisionEvaluations`** — بطاقة من 29 بنداً في 10 محاور، كل بند من 1 إلى 5:

```json
{
  "contractId": 12,
  "documentDate": "2026-12-27",
  "siteEngineerName": "مهندس الموقع",
  "supervisingEngineerName": "المهندس المشرف",
  "recommendation": 1,
  "scores": [ { "criterionId": 1, "score": 4 } ],
  "summary": null,
  "rowVersion": null
}
```

- `GET Criteria` يعيد المحاور وبنودها لنموذج جديد. وفي `Get/{id}` تأتي `axes` ومعها العلامات والمجاميع.
- تُحفظ البطاقة ناقصة وتُكمَل لاحقاً. `scoredCount` من `criteriaCount`. النسبة `percent` والتصنيف `gradeName` فارغان حتى تكتمل البنود، ولا تُرسل قبل ذلك.
- `recommendation`: `1` الاستمرار، `2` الاستمرار مع إنذار، `3` تقليص الأعمال، `4` إيقاف التعاقد مستقبلاً. الرابعة **لا توقف المقاول وحدها**: تنبّه من يملك صلاحية إيقافه.

## 13. الطباعة — `GET SupervisionDocuments/Print/{id}`

لكل الأنواع. يعيد المشترك: `branchName` للترويسة، `documentDateHijri`، الجهة المالكة والفرع التنفيذي والموقع والمحافظة وطبيعة المشروع، أمر التنفيذ، كتاب انتهاء الأعمال، و`signatures`: لكل توقيع بياناته و`image` صورته كما كانت لحظة القرار و`decidedAtHijri`. وتفاصيل النوع من صفحته (`Get/{id}`).

- الصور `data:` جاهزة للعرض. `image=null` يعني مربعاً فارغاً.
- أعضاء اللجنة الذين يوقّعون على الورق (`members[].signsElectronically=false`) لهم مربعات فارغة تُملأ باليد، ومعهم المقاول ومندوب المالك في 45، والمسلّم والمستلم في 46.
- تُطبع قبل اكتمال التواقيع أيضاً، لتُوقَّع ورقتها.

## 14. ما زاد على صفحات المرحلتين 1 و2

- **العقد:** الحالتان `6` مستلم مؤقتاً و`7` مستلم نهائياً تظهران الآن، وتمتلئ `warrantyStart` و`warrantyEnd`. وتنبيه جديد في `warnings` إن انتهى الضمان بلا استلام نهائي. بعد `7` لا يُضاف إلى العقد من الورق إلا «كتاب أو وثيقة أخرى».
- **`draftDocumentsCount`** صار يعدّ كل ما لم يُؤرشف: المسودة وما ينتظر التواقيع والمرفوض. سمّه «قيد الإنجاز» بدل «مسودات».
- **الكفالة:** `contractStatus`، و**`releaseNeedsReason`**: الإفراج عن التأمين النهائي قبل الاستلام النهائي يحتاج سبباً. اجعل حقل السبب إلزامياً حين تكون `true`.
- **المقاول:** `rating` في التفاصيل والقائمة، من بطاقات تقييمه المؤرشفة في كل عقوده: `count`، `averagePercent`، `averageGradeName`، وآخر بطاقة (`lastDate`، `lastPercent`، `lastGradeName`، `lastRecommendationName`). تأتي `null` لمن لا يملك `ViewSupervisionEvaluations` أو لمقاول بلا تقييم.
- **قائمة الوثائق** تعرض الأنواع الجديدة لمن يملك صلاحياتها، والفلتر `status` صار فيه `2` و`4`.
- **وثائق المرحلة 2** لم تتغير: `isElectronic=false`، ولا `canSubmit` فيها.
- **القوائم الثابتة** (`SupervisionLookups/Enums`) زاد فيها: `signerRole`، `approvalDecision`، `acceptanceResult`، `evaluationRecommendation`، `evaluationGrade`، `checkedReferences`، `qualityCheckResult`. و`visitType` و`checkResult` كما كانتا في نموذج الزيارة.

## 15. الإشعارات والتحديث اللحظي

| `type` | متى | `relatedEntityType` | الوجهة |
|---|---|---|---|
| `SupervisionApprovalRequested` | جاء دور توقيعك على وثيقة | `SupervisionDocument` | صفحة الوثيقة |
| `SupervisionDocumentDecided` | وثيقة أعددتها رُفضت أو اعتُمدت، أو اكتملت تواقيعها وبقيت صورتها | `SupervisionDocument` | صفحة الوثيقة |
| `SupervisionContractMilestone` (من المرحلة 2) | صار يشمل: استُلم عقد مؤقتاً أو نهائياً، أو رُفض استلامه | `SupervisionContract` | صفحة العقد، تبويب الاستلام |
| `SupervisionNextStep` | حلّت خطوة لك: عقد ينتظر لجنة استلام، انتهاء متأخر وينتظر كتاب غرامة، تشكّلت لجنة وحان إعداد تقاريرها، غرامة تُحسم، عقد استُلم نهائياً وينتظر تأميناته، تقييم يوصي بإيقاف مقاول | `SupervisionContract` | صفحة العقد، تبويب الاستلام |
| `SupervisionNextStep` | أنت عضو في لجنة استلام | `SupervisionDocument` | قرار تشكيلها |
| `SupervisionWarrantyEnding` | بقي شهر على نهاية ضمان عقد ولم تتشكل لجنة استلامه النهائي | `SupervisionContract` | صفحة العقد، تبويب الاستلام |

- **`SupervisionDocument` يحتاج `kind` لمعرفة الصفحة**، والإشعار لا يحمله. اطلب `GET SupervisionDocuments/Get/{relatedEntityId}` ثم وجّه بحسب `kind` (جدول القسم 2). مسار وسيط واحد مثل `/supervision/open/:id` يكفي.
- **التحديث اللحظي** بالموضوع `supervision` والمفاتيح نفسها: `SupervisionDocument:{id}` لصفحة أي وثيقة، و`SupervisionContract:{id}` لتبويب الاستلام. وصفحة «بانتظار توقيعي» على `SupervisionDocument` بلا رقم.
- قراران في اللحظة نفسها على وثيقة واحدة يُقبلان معاً (الخادم يعيد المحاولة). وإن سبقك زميل إلى توقيع المنصب نفسه، أو سُحبت الوثيقة، ردّ 400 أو 404 برسالة عربية: اعرضها وأعد التحميل.

## 16. صفحة الأدوار

29 صلاحية جديدة في قسم «الإشراف الهندسي». عند أول تشغيل تُعطى لـ SuperAdmin وحده.

| المجموعة | الصلاحيات |
|---|---|
| تقارير الجودة | `ViewSupervisionQualityReports`، `CreateSupervisionQualityReport`، `EditSupervisionQualityReport`، `DeleteSupervisionQualityReport` |
| مطابقة الكشوف | `ViewSupervisionPriceMatches`، `CreateSupervisionPriceMatch`، `EditSupervisionPriceMatch`، `DeleteSupervisionPriceMatch` |
| الاستلام والتسليم للاستثمار | `ViewSupervisionAcceptances`، `CreateSupervisionAcceptance`، `EditSupervisionAcceptance`، `DeleteSupervisionAcceptance` |
| غرامات التأخير | `ViewSupervisionPenalties`، `CreateSupervisionPenalty`، `EditSupervisionPenalty`، `DeleteSupervisionPenalty` |
| تقييم المقاولين | `ViewSupervisionEvaluations`، `CreateSupervisionEvaluation`، `EditSupervisionEvaluation`، `DeleteSupervisionEvaluation` |
| التوقيع | `SignSupervisionAsBranchHead`، `SignSupervisionAsProjectManagement`، `SignSupervisionAsQualityControl`، `SignSupervisionAsSurvey`، `SignSupervisionAsPricing`، `SignSupervisionAsWarehouses`، `SignSupervisionAsFinance`، `SignSupervisionAsContracts`، `SignSupervisionAsMember` |

- **الإرسال للتوقيع بصلاحية تعديل النوع**، لا بصلاحية مستقلة. ومثلها سحبه. أما إعادة المؤرشفة فبصلاحية `ArchiveSupervisionDocument`.
- رئيس قسم يوقّع فقط يكفيه توقيع منصبه مع `ViewNotifications`.
- عضو اللجنة يحتاج `SignSupervisionAsMember` ليوقّع في النظام، وإلا وقّع على الورق.
- نصوص بعض صلاحيات المرحلة 2 تغيّرت، وتأتي من الخادم.

## 17. ما ليس في هذه المرحلة

- الكشوف المالية نفسها: مطابقة الكشوف تُكتب كمياتها باليد أو من Excel حتى يصل نموذج ST_01.
- المناقصات والعروض: المرحلة 4.
- تقارير الإشراف في مركز التقارير.
