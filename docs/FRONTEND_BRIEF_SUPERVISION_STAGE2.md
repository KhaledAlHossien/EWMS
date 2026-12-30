# موجز للواجهة: فرع الإشراف الهندسي — المرحلة 2: المتابعة الميدانية (2026-12-26)

التعديل في الخادم فقط، وفوق المرحلة 1 (`docs/FRONTEND_BRIEF_SUPERVISION_STAGE1.md`). اسم الـ migration هو `Engineering_Supervision_Stage2`. لا تغيير يكسر شيئاً في صفحات المرحلة 1، وما زاد عليها مجموع في القسم 10.

> **المرحلة 3 بُنيت (2026-12-27):** `docs/FRONTEND_BRIEF_SUPERVISION_STAGE3.md`. تضيف إلى صفحات هذا الموجز أنواع وثائق تُوقَّع إلكترونياً (`isElectronic=true`) بحالتين جديدتين `2` و`4`، وحصراً فعلياً (42)، ومطابقة مواد عند الاستلام (44).

## 1. ماذا تفعل هذه المرحلة

النظام على الشبكة الداخلية فقط. الموظف يخرج إلى الموقع بورقة، ويُدخل ما فيها بعد أن يعود. لذلك لكل ورقة دورة واحدة:

```
مسودة (برقم النظام) ──▶ رفع صورة الورقة الموقّعة ──▶ أرشفة: تُقفل، ويظهر أثرها على العقد
      ▲                                                        │
      └──────────────── إعادة إلى مسودة بسبب ──────────────────┘
```

وفيها خمسة أشياء:

1. **الوثائق العامة:** قرار لجنة التنفيذ، استلام الموقع من المالك، أمر المباشرة، كتاب انتهاء الأعمال، وورق الأرشيف (دفتر المساحة، التقرير اليومي، محضر الاجتماع، أي كتاب آخر).
2. **الزيارات الميدانية:** تُسجَّل قبل الخروج وتُطبع ورقتها، ثم تُدخل نتائجها وصورها.
3. **الملاحظات:** تفتحها زيارة وتغلقها زيارة بعدها، برقم مرجع ثابت داخل العقد.
4. **حصر الكميات ومطابقة مواد المستودع:** يدوياً أو من Excel.
5. **متابعة محسوبة** للعقد والمشروع: المدة المنقضية، التأخير، نسبة الإنجاز، الملاحظات المفتوحة، مع إشعارات تلقائية.

## 2. الصفحات المقترحة

في قسم «الإشراف الهندسي» نفسه:

| الصفحة | المسار المقترح | تظهر لمن يملك |
|---|---|---|
| الزيارات الميدانية | `/supervision/visits` و`/supervision/visits/:id` | `ViewSupervisionVisits` أو `EnterSupervisionVisitResults` |
| الملاحظات | `/supervision/findings` و`/supervision/findings/:id` | `ViewSupervisionVisits` |
| حصر الكميات | `/supervision/quantities` و`/supervision/quantities/:id` | `ViewSupervisionQuantities` |
| مطابقة المواد | `/supervision/materials` و`/supervision/materials/:id` | `ViewSupervisionMaterials` |
| الوثائق | `/supervision/documents` و`/supervision/documents/:id` | أي من صلاحيات العرض الأربع (انظر القسم 4) |
| ورقة الزيارة للطباعة | `/supervision/visits/print/:id` خارج الـ layout | مثل الزيارات |

تبويبات جديدة في صفحة العقد:

| التبويب | يظهر لمن يملك | يُقرأ من |
|---|---|---|
| الوثائق | أي من صلاحيات العرض الأربع | `SupervisionDocuments/GetAll?contractId={id}` |
| الزيارات | `ViewSupervisionVisits` أو `EnterSupervisionVisitResults` | `SupervisionVisits/GetAll?contractId={id}` |
| الملاحظات | `ViewSupervisionVisits` | `SupervisionFindings/GetAll?contractId={id}` |
| الكميات المنفذة | `ViewSupervisionQuantities` | `SupervisionQuantityReports/Summary/{id}`، ومحاضره من `GetAll?contractId={id}` |
| مطابقة المواد | `ViewSupervisionMaterials` | `SupervisionMaterialReports/GetAll?contractId={id}` |

وفي صفحة المشروع: الوثائق والزيارات والملاحظات بالمسارات نفسها مع `projectId={id}`.

## 3. ما تشترك فيه كل الوثائق

القواعد العامة في موجز المرحلة 1 (القسم 3) سارية هنا كلها: الأسماء من الخادم، الأزرار من الأعلام، `rowVersion`، الترقيم، شكل الأخطاء.

- **الزيارة ومحضر الحصر وتقرير المواد وثائق أيضاً.** رقمها هو `document.id`، وهو نفسه في `SupervisionVisits/Get/{id}` و`SupervisionDocuments/Get/{id}` والمرفقات.
- **`document`** رأس موحّد يأتي في كل الردود (وفي `SupervisionDocuments` هو الرد نفسه): المشروع والعقد، النوع، الرقم، التاريخ، الحالة، من عليها، والأعلام. مكوّن واحد لرأس الوثيقة يكفي الصفحات كلها.
- **الأرقام:** `number` رقم النظام ويُعطى تلقائياً (`P03-26-0005`). `paperNumber` ما كُتب على الورقة، اختياري ونص حر.
- **المصدر `source`** إلزامي في كل النماذج: `1` من الإدارة، `2` وارد من الفرع التنفيذي.
- **`documentDate`** تاريخ الورقة، ولا يكون في المستقبل.
- **`people`:** أسماء من على الورقة بترتيبهم، حتى 20. كل واحد إما موظف (`userId`) أو اسم مكتوب (`name`)، ومعه `title` اختياري. الموظفون من `SupervisionLookups/Employees`. هذه أسماء تُؤرشف، **وليست توقيعاً إلكترونياً**، فلا أزرار اعتماد ولا «بانتظار توقيعي».
- **`people: null` في التعديل** تعني بلا تغيير، والقائمة الفارغة تحذف الأسماء. (الزيارة لا تبقى بلا اسم.)

### الأزرار

| الزر | العَلَم | الطلب |
|---|---|---|
| تعديل، حذف | `canEdit`، `canDelete` | من مسار النوع نفسه. المسودة وحدها، والحذف لمسودة بلا مرفقات |
| رفع ملف | `canAttach` | `SupervisionAttachments/Upload?ownerType=9&ownerId={id}` |
| أرشفة | `canArchive` | `PUT SupervisionDocuments/Archive/{id}` `{rowVersion}` |
| إعادة إلى مسودة | `canReturnToDraft` | `PUT SupervisionDocuments/ReturnToDraft/{id}` `{reason, rowVersion}` |

- **الأرشفة والإعادة لكل الأنواع** من هذين المسارين، ومنها الزيارات والحصر والمواد. الرد رأس الوثيقة وحده، فأعد تحميل الصفحة بعدهما.
- **`archiveBlockedReason`:** جملة تقول ما ينقص المسودة لتُؤرشف. اعرضها بجانب زر معطّل. أكثرها ظهوراً «ارفع صورة الوثيقة الموقّعة أولاً…»، فالمرفق المطلوب نوعه `kind=1`.
- **`warnings`** (في التفاصيل): تنبيهات تُعرض أعلى الصفحة ولا تمنع. النظام لا يرفض ورقة حدثت في الواقع، بل يؤرشفها وينبّه.
- **الحالة:** `1` مسودة، `3` مؤرشفة، `5` ملغاة (للزيارات فقط). `statusReason` سبب الإلغاء أو آخر إعادة إلى مسودة.
- كل عملية تُسجَّل في سجل المشروع (`SupervisionActivityLogs/ByProject/{projectId}`).

## 4. الوثائق — `api/SupervisionDocuments`

| الطلب | الصلاحية |
|---|---|
| `GET GetAll` و`GET Get/{id}` | أي من: `ViewSupervisionDocuments`، `ViewSupervisionVisits`، `ViewSupervisionQuantities`، `ViewSupervisionMaterials` |
| `POST Create` | `CreateSupervisionDocument` |
| `PUT Update/{id}` | `EditSupervisionDocument` |
| `DELETE Delete/{id}` | `DeleteSupervisionDocument` |
| `PUT Archive/{id}` و`PUT ReturnToDraft/{id}` | `ArchiveSupervisionDocument` مع صلاحية عرض النوع |

- **القائمة ملف كامل** للمشروع أو العقد: فيها كل الأنواع التي يملك المستخدم صلاحية عرضها. النقر على النوع `4` يفتح صفحة الزيارة، و`5` محضر الحصر، و`7` تقرير المواد.
- **الفلاتر:** `search`، `branchId`، `projectId`، `contractId`، `kind`، `status`، `source`، `from`/`to`، و`awaitingScan=true` (مسودات بلا صورة موقّعة). تصلح `awaitingScan` تبويباً سريعاً «تنتظر الصورة».

### الأنواع التي تُنشأ من هذه الصفحة

| `kind` | النوع | العقد | حقول إلزامية إضافية | أثر الأرشفة |
|---|---|---|---|---|
| 1 | قرار تشكيل لجنة التنفيذ | اختياري | `members`: رئيس واحد (`role=1`) والباقي أعضاء (`role=2`) | — |
| 2 | محضر استلام الموقع من الجهة المالكة | اختياري | `siteHandoverDate` | — |
| 3 | محضر تسليم الموقع وأمر المباشرة | إلزامي | `effectiveDate` = تاريخ المباشرة | العقد يصير «قيد التنفيذ» وتبدأ مدته |
| 8 | كتاب انتهاء الأعمال | إلزامي | `effectiveDate` = الانتهاء الفعلي | العقد يصير «انتهت الأعمال» |
| 9 | دفتر المساحة | اختياري | `summary` | — |
| 10 | تقرير يومي | اختياري | `summary` | — |
| 11 | محضر اجتماع | اختياري | `summary` | — |
| 12 | كتاب أو وثيقة أخرى | اختياري | `summary` | — |

- «العقد اختياري» يعني أن الوثيقة قد تخص المشروع كله.
- النوع والمشروع والعقد لا تتغير بعد الإضافة.
- `members` للنوع 1 وحده: `{userId? أو name?, role, jobTitle?}` حتى 30. أرسلها كاملة في كل تعديل.

```json
{
  "projectId": 7,
  "kind": 3,
  "contractId": 12,
  "source": 2,
  "paperNumber": "44/م",
  "documentDate": "2026-12-20",
  "effectiveDate": "2026-12-20",
  "siteHandoverDate": "2026-12-19",
  "summary": null,
  "people": [
    { "userId": 51, "title": "ممثل فرع الإشراف" },
    { "name": "ممثل المقاول", "title": "المقاول" }
  ],
  "members": null,
  "rowVersion": null
}
```

- **النوعان 3 و8** واحد من كل منهما لكل عقد. يُسجَّلان مسودةً متى وُقّع العقد، والأرشفة تنتظر: تصديق العقد لأمر المباشرة، والمباشرة لكتاب الانتهاء.
- **التراجع:** إعادة أمر المباشرة إلى مسودة تعيد العقد إلى «مصدَّق بانتظار المباشرة». وتُمنع إن كان للعقد محضر حصر مؤرشف أو سُجّل انتهاء أعماله. اطلب تأكيداً قبل أرشفة النوعين 3 و8 وقبل إعادتهما.

## 5. الزيارات الميدانية — `api/SupervisionVisits`

| الطلب | الصلاحية | ملاحظات |
|---|---|---|
| `GET GetAll` و`GET Get/{id}` | `ViewSupervisionVisits` أو `EnterSupervisionVisitResults` | |
| `GET Sheet/{id}` | مثلهما | بيانات الورقة للطباعة |
| `POST Create` | `CreateSupervisionVisit` | قبل الخروج |
| `PUT Update/{id}` | `EditSupervisionVisit` | الموعد والنوع ومن يخرج |
| `PUT Results/{id}` | `EditSupervisionVisit`، أو `EnterSupervisionVisitResults` لمن اسمه عليها | بعد العودة (`canEnterResults`) |
| `PUT Cancel/{id}` | `EditSupervisionVisit` | `{reason, rowVersion}` لزيارة لم تتم (`canCancel`) |
| `DELETE Delete/{id}` | `DeleteSupervisionVisit` | المسجّلة خطأً |

**صلاحيتان مختلفتان:** `EnterSupervisionVisitResults` وحدها للمهندس الذي يخرج: يرى زياراته فقط، ويُدخل نتائجها ويرفع صورها، ولا يرى غيرها. و`ViewSupervisionVisits` لمن يتابع زيارات الفرع كلها.

### الحالات (`state`، محسوبة في الخادم)

```
1 مخططة ──حان موعدها──▶ 2 تنتظر النتائج ──إدخال النتائج──▶ 3 تنتظر الأرشفة ──أرشفة──▶ 4 مؤرشفة
     └──────── إلغاء بسبب ────────▶ 5 ملغاة ──إعادة إلى مسودة──▶ تعود مخططة
```

- `resultsOverdue=true`: مضت المهلة المحددة في الإعدادات (`visitEntryDays`) ولم تُدخل النتائج. اعرض شارة حمراء.
- **الفلاتر:** `search`، `branchId`، `projectId`، `contractId`، `visitType`، `state`، `userId`، `mine`، `from`/`to`. تبويبات سريعة مقترحة: «زياراتي» (`mine=true`)، «تنتظر النتائج» (`state=2`)، «تنتظر الأرشفة» (`state=3`).

### قبل الخروج

```json
{
  "contractId": 12,
  "visitType": 1,
  "source": 1,
  "plannedAt": "2026-12-28T09:30:00",
  "paperNumber": null,
  "summary": "متابعة صب الأعمدة",
  "people": [ { "userId": 54 } ],
  "rowVersion": null
}
```

- العقد موقّع على الأقل. `visitType`: `1` دورية، `2` نهائية، `3` طارئة.
- `people` واحد على الأقل. الموظف منهم يصله إشعار بالتكليف وبتغيّر الموعد وبالإلغاء.
- **الوقت محلي بلا `Z`.** يُقبل موعد ماضٍ لزيارة تمت ولم تُسجَّل في وقتها.
- **زيارة تقريرها وارد من الفرع التنفيذي:** `source=2` ومعها أسماء من خرجوا منهم.

### ورقة الزيارة للطباعة

`GET Sheet/{id}` يعيد بيانات النموذج الورقي P_03: رأس الوثيقة، نوع الزيارة وموعدها (ميلادي وهجري)، الزيارة السابقة، الجهة المالكة والفرع التنفيذي والموقع والمحافظة وطبيعة المشروع، المنقضي من المدة، و`openFindings` (الملاحظات المفتوحة بمراجعها ومواعيدها). ومن `document.contract` المقاول والمدة العقدية وتاريخا المباشرة والانتهاء العقدي.

ما يُكتب في الموقع يُطبع فارغاً: الأعمال الجارية، جدول الفحوص (العمل أو المادة، المستند المرجعي، مطابق / غير مطابق / يلزم فحص)، ملاحظات جديدة، نتيجة متابعة كل ملاحظة مفتوحة، التوصيات، موعد الزيارة التالية، والتواقيع.

### بعد العودة: `PUT Results/{id}`

```json
{
  "visitedAt": "2026-12-28T10:00:00",
  "contractorRepresentative": "ممثل المقاول",
  "siteEngineer": "مهندس الموقع",
  "worksInProgress": "صب أعمدة الطابق الأول",
  "workProgressPercent": 35,
  "recommendations": "تأمين مضخة احتياطية",
  "referredTo": "فرع دمشق",
  "nextVisitDate": "2027-01-05",
  "people": null,
  "findings": [
    { "id": null, "contractItemId": 501, "description": "تشقق في جدار القبو", "location": "القبو، المحور 3",
      "priority": 1, "correctiveAction": "إزالة وإعادة صب", "responsibleParty": "المقاول", "dueDate": "2027-01-02" }
  ],
  "checks": [
    { "contractItemId": 501, "subject": "خرسانة الأساسات", "reference": "محضر مخبر 12", "result": 3, "findingIndex": 0, "findingId": null },
    { "contractItemId": null, "subject": "حديد التسليح", "reference": null, "result": 1 }
  ],
  "followUps": [
    { "findingId": 88, "result": 1, "treatment": "أُعيد الصب", "evidence": "صورة وقياس بحضور مهندس الموقع", "dueDate": null },
    { "findingId": 89, "result": 2, "treatment": null, "evidence": null, "dueDate": "2027-01-10" }
  ],
  "rowVersion": "…"
}
```

- **يُحفظ أكثر من مرة حتى الأرشفة.** كل قائمة من الأربع: `null` بلا تغيير، والقائمة المرسلة تحل محل القديمة، والفارغة تحذفها.
- **`findings`** ملاحظات فتحتها هذه الزيارة. `id` فارغ لملاحظة جديدة، والقائمة الراجعة فيها أرقامها ومراجعها (`refNumber`). أعد إرسال كل ملاحظة بـ`id` عند التعديل، وإلا عُدّت محذوفة وجديدة.
- **`checks`** جدول الفحوص. `result`: `1` مطابق، `3` غير مطابق، `5` يلزم فحص. لربط فحص بملاحظة: `findingIndex` ترتيبها في `findings` من النموذج نفسه (يبدأ من 0)، أو `findingId` لملاحظة سابقة على العقد. أرسل واحداً منهما.
- **`followUps`** متابعة ما فتحته زيارات سابقة. المتاح للمتابعة يأتي في `pendingFindings` من `Get/{id}` (للمسودة فقط). `result`: `1` مغلقة ودليلها `evidence` إلزامي، `2` متابعة مطلوبة، ومعها `dueDate` جديد اختياري.
- **بند العقد `contractItemId`** اختياري في الفحص والملاحظة. البنود من `SupervisionContracts/Get/{id}`، وتحتاج `ViewSupervisionContracts`. من لا يملكها أخفِ عنه الحقل.
- **الصور:** ارفعها بعد حفظ النتائج بنوع `kind=2` ومعها `findingId` لتظهر تحت ملاحظتها (القسم 9).
- **مواعيد المعالجة والزيارة التالية** لا تكون قبل يوم الزيارة.
- **رسالة نادرة:** إن حفظ مستخدمان نتائج زيارتين لعقد واحد في اللحظة نفسها رد الخادم على أحدهما بـ 400 «أضاف مستخدم آخر ملاحظة على العقد في اللحظة نفسها، فلم يُحفظ شيء — أعد المحاولة». أبقِ النموذج مفتوحاً ليعيد الحفظ.
- الحدود: 100 ملاحظة و200 فحص و500 متابعة في الزيارة.

## 6. الملاحظات — `api/SupervisionFindings`

`GET GetAll` و`GET Get/{id}` بصلاحية `ViewSupervisionVisits`. للقراءة فقط، فالملاحظة تُفتح وتُتابع من نتائج الزيارات وحدها.

- **الفلاتر:** `search`، `branchId`، `projectId`، `contractId`، `status` (`1` مفتوحة، `2` مغلقة)، `priority` (`1` عاجلة، `2` عادية)، `overdue=true`.
- **الترتيب:** المفتوحة الأقرب موعداً، ثم المفتوحة بلا موعد، ثم المغلقة.
- **المرجع `refNumber`** تسلسل داخل العقد ولا يتغير. اعرضه مع رقم العقد.
- `isOverdue` و`overdueDays` للمفتوحة التي فات موعدها. `firstDueDate` أول موعد أُعطي لها، و`dueDate` الحالي بعد التمديد.
- **التفاصيل:** `followUps` مسار الملاحظة زيارةً زيارة، و`photos` صورها من كل الزيارات (بلا أزرار تعديل، فتعديلها من صفحة الزيارة).

## 7. حصر الكميات — `api/SupervisionQuantityReports`

| الطلب | الصلاحية |
|---|---|
| `GET GetAll` و`GET Get/{id}?allItems=` و`GET Summary/{contractId}` و`GET Template/{id}` | `ViewSupervisionQuantities` |
| `POST Create` | `CreateSupervisionQuantityReport` |
| `PUT Update/{id}` و`POST ImportLines/{id}?dryRun=true` (حقل `file`) | `EditSupervisionQuantityReport` |
| `DELETE Delete/{id}` | `DeleteSupervisionQuantityReport` |

```json
{
  "contractId": 12,
  "source": 2,
  "paperNumber": "1/ح",
  "documentDate": "2026-12-26",
  "stageNumber": 1,
  "isFinal": false,
  "isCumulative": false,
  "periodFrom": "2026-12-21",
  "periodTo": "2026-12-26",
  "progressPercent": 40,
  "summary": null,
  "people": [ { "name": "ممثل المقاول", "title": "المقاول" } ],
  "lines": [
    { "contractItemId": 501, "executionQuantity": 12, "supervisionQuantity": 11.5, "contractorQuantity": 13, "note": null }
  ],
  "rowVersion": null
}
```

- **ثلاث كميات لكل بند كما في الورقة.** المعتمد في الحساب كمية فريق الإشراف إن كُتبت، وإلا كمية فريق التنفيذ. كمية المقاول للمقارنة ولا تُحسب وحدها. الناتج في `measuredQuantity`.
- **`isCumulative` أهم حقل في النموذج.** `false` (الافتراضي): كميات الفترة وحدها، تُضاف إلى ما قبلها. `true`: الكميات من بداية العقد. اعرضه خياراً واضحاً بنصيه لا مربع اختيار صغيراً.
- **شاشة الإدخال:** `Get/{id}?allItems=true` يعيد كل بنود العقد، وما لم يُدخل منها `id=0` وبلا كميات. ومع كل بند `contractQuantity` و`previousQuantity` (ما قبل هذا المحضر) و`totalQuantity` (بعده) و`overrunQuantity` (الزائد عن العقد، يُلوَّن).
- **`lines` قائمة كاملة:** البند الغائب يُحذف، و`null` بلا تغيير. أرسل البنود التي فيها كمية فقط.
- **لا يُؤرشف محضر قبل أمر المباشرة**، ولا يدخل في الحساب قبل أرشفته. قبلها يعيد `Get/{id}` في `measuredPercent` و`executedValue` ما ستصير إليه الأرقام لو أُرشف الآن.
- `progressPercent` النسبة المكتوبة في الورقة، و`measuredPercent` المحسوبة من البنود وأسعار العقد. اعرضهما جنباً إلى جنب.

**`Summary/{contractId}`** (تبويب «الكميات المنفذة»): لكل بند كمية العقد والمنفَّذ والمتبقي والنسبة وقيمته، ومجموعها `measuredPercent` و`executedValue`، وآخر محضر، و`hasFinalReport`.

### الاستيراد من Excel

1. تُضاف الوثيقة أولاً (`lines: null`).
2. `Template/{id}` ينزّل ملفاً ببنود العقد جاهزة، فتُملأ الكميات فقط.
3. معاينة `dryRun=true` ثم حفظ `dryRun=false`، بشكل الرد نفسه في استيراد جدول الكميات. كميات الملف تحل محل كميات المحضر كلها.

الأعمدة: كود البند، وصف البند، الوحدة، كمية فريق التنفيذ، كمية فريق الإشراف، كمية المقاول، ملاحظات. ويُقبل جدول النموذج الورقي P_04 بعناوينه. السطر بلا كمية يُتجاوز. ‎`.xlsx` حتى 5MB و5000 سطر.

## 8. مطابقة المواد — `api/SupervisionMaterialReports`

المسارات كالحصر بلا `Summary`، وصلاحياتها `ViewSupervisionMaterials` و`Create/Edit/DeleteSupervisionMaterialReport`.

```json
{
  "contractId": 12,
  "source": 2,
  "paperNumber": null,
  "documentDate": "2026-12-26",
  "warehouseName": "المستودع المركزي",
  "receivedByName": "أمين الموقع",
  "receivedDate": "2026-12-22",
  "withdrawalReportNumber": "77",
  "withdrawalReportDate": "2026-12-22",
  "controlReportNumber": null,
  "controlReportDate": null,
  "quantityReportId": 340,
  "summary": null,
  "people": null,
  "lines": [
    { "materialCode": "1.10", "material": "حديد مبروم قطر 12", "unit": "طن", "withdrawnQuantity": 20,
      "executedQuantity": 18.5, "returnedQuantity": 1, "unitPrice": 650, "proposedAction": "إعادة الباقي إلى المستودع" }
  ],
  "rowVersion": null
}
```

- **الفرق** `differenceQuantity` = المسحوبة − المنفذة − المعادة، و`differenceValue` = الفرق × السعر. يحسبهما الخادم. احسبهما في الشاشة للعرض أثناء الإدخال فقط.
- المجاميع في القائمة: `linesCount`، `differencesCount`، `differencesValue`.
- **`quantityReportId`** محضر حصر من العقد نفسه (اختياري)، من `SupervisionQuantityReports/Pick/{contractId}` (المؤرشفة وحدها، ولا يلزمها عرض الكميات) أو `GetAll?contractId=`. المحضر المذكور في تقرير مواد لا يُحذف.
- **السعر بلا عملة** في النموذج الورقي، فاكتب «السعر الإفرادي» بلا رمز.
- الاستيراد كالحصر: ينزّل القالب بمواد التقرير، أو بسطر مثال يُتجاوز عند الرفع. `amount` في الرد مجموع قيم الفروق.

## 9. المرفقات

المكوّن نفسه مع `ownerType=9` لكل أنواع الوثائق.

- **`kind=1` صورة الوثيقة الموقّعة:** شرط الأرشفة. آخر صورة موقّعة لوثيقة مؤرشفة لا تُحذف ولا يُغيَّر نوعها.
- **`kind=2` صورة ميدانية:** في الزيارة تُربط بملاحظة: `POST Upload?ownerType=9&ownerId={visitId}&kind=2&caption=&findingId={id}`. الملاحظة من عقد الزيارة نفسه، ولو فتحتها زيارة أخرى. فاعرض زر «أضف صورة» بجانب كل ملاحظة ومتابعة.
- الرد فيه `findingId` و`findingRefNumber`.
- **عند التعديل `PUT Update/{id}` أرسل `findingId` دائماً** مع `kind` و`caption`. إن غاب فُكّ الربط.
- **صور آيفون HEIC صارت مقبولة** في كل مرفقات الإشراف. المتصفح لا يعرضها، فتأتي `previewable=false` ولها زر تنزيل فقط.

## 10. ما زاد على صفحات المرحلة 1

**العقد** (`SupervisionContracts`):

- `commencementDate` و`plannedEndDate` و`actualEndDate` صارت تمتلئ، وصارت الحالتان `4` قيد التنفيذ و`5` انتهت الأعمال تظهران.
- `documentsCount` و`draftDocumentsCount`. العقد الذي عليه وثائق لا يُحذف.
- `followUp` لمتابعته (في القائمة والتفاصيل):

| الحقل | المعنى |
|---|---|
| `elapsedPercent`، `daysLeft`، `delayDays` | المدة المنقضية (قد تتجاوز 100)، الباقي، التأخير بالأيام |
| `progressPercent`، `progressIsMeasured` | نسبة الإنجاز المعروضة، وهل هي مقيسة من محاضر الحصر أم تقديرية |
| `measuredPercent`، `measuredAt`، `executedValue` | المقيسة وقيمتها بعملة العقد. فارغة لمن لا يملك `ViewSupervisionQuantities` |
| `estimatedPercent`، `estimatedAt` | آخر تقدير مكتوب. لا يصل إلا بصلاحية عرض مصدره (زيارة أو محضر أو كتاب انتهاء) |
| `lastVisitAt`، `nextVisitAt`، `visitsAwaitingResults` | الزيارات. فارغة لمن لا يملك `ViewSupervisionVisits` |
| `openFindings`، `overdueFindings`، `urgentFindings` | الملاحظات. مثلها |

- مقترح للعرض: شريطان، «المدة» من `elapsedPercent` و«الإنجاز» من `progressPercent`. تقدُّم الأول على الثاني هو التأخر الفعلي.
- `warnings` زاد فيها: التأخير، تجاوز مدة التأخير المسموحة، تجاوز قيمة العقد أو كميات بنوده، وملاحظات فات موعدها.
- فلتر جديد `GetAll?delayed=true`: عقود قيد التنفيذ تجاوزت مدتها.

**المشروع** (`SupervisionProjects`): `documentsCount` و`draftDocumentsCount`، و`followUp` مجموعاً من عقوده الموقّعة: `progressPercent` (متوسط مرجَّح بقيم العقود)، `delayedContracts`، `delayDays`، ومواعيد الزيارات والملاحظات. تأتي `progressPercent` فارغة إن لم تُعرف نسبة أي عقد، أو اختلفت العملات ونقص سعر الصرف في أحد العقود. عندها اكتب «—».

**الإعدادات:** `visitEntryDays` صار له أثر: مهلة إدخال نتائج الزيارة.

**القوائم الثابتة** (`SupervisionLookups/Enums`) زاد فيها: `documentKind`، `documentSource`، `documentStatus`، `committeeRole`، `visitType`، `visitState`، `checkResult`، `findingPriority`، `findingStatus`، `followUpResult`.

## 11. الإشعارات والتحديث اللحظي

الوجهة من `relatedEntityType` كما في المرحلة 1:

| `type` | متى | `relatedEntityType` | الوجهة |
|---|---|---|---|
| `SupervisionVisitAssigned` | كُلّفت بزيارة، أو تغيّر موعدها، أو أُلغيت أو رُفع اسمك عنها | `SupervisionVisit` | صفحة الزيارة |
| `SupervisionVisitResultsDue` | مضت مهلة إدخال نتائجها | `SupervisionVisit` | صفحة الزيارة |
| `SupervisionNextVisitDue` | قرب موعد الزيارة التالية ولم تُسجَّل | `SupervisionContract` | صفحة العقد |
| `SupervisionFindingsOverdue` | ملاحظات فات موعد معالجتها | `SupervisionContract` | صفحة العقد، تبويب الملاحظات |
| `SupervisionContractTime` | انقضى 25% أو 50% أو 75% من المدة، أو بقي أسبوع، أو انتهت | `SupervisionContract` | صفحة العقد |
| `SupervisionQuantitiesConsumed` | بلغ المنفَّذ 80% من كميات العقد | `SupervisionContract` | صفحة العقد، تبويب الكميات |
| `SupervisionContractMilestone` | بدأت مدة عقد أو انتهت أعماله | `SupervisionContract` | صفحة العقد |

من رُفع اسمه عن زيارة قد لا يملك فتحها، فيرد الخادم 403. اعرض الرسالة وأعده إلى قائمته.

**التحديث اللحظي** بالموضوع نفسه `supervision`:

| الصفحة | المفاتيح |
|---|---|
| وثيقة أو محضر أو تقرير | `SupervisionDocument:{id}` |
| زيارة | `SupervisionDocument:{id}` و`SupervisionContract:{contractId}` (لتتحدث `pendingFindings`) |
| ملاحظة | `SupervisionFinding:{id}` |
| عقد، مشروع | مفتاحهما كما كان، فكل ما بداخلهما يحمله |

## 12. صفحة الأدوار

18 صلاحية جديدة في قسم «الإشراف الهندسي». عند أول تشغيل تُعطى لـ SuperAdmin وحده.

| المجموعة | الصلاحيات |
|---|---|
| الوثائق | `ViewSupervisionDocuments`، `CreateSupervisionDocument`، `EditSupervisionDocument`، `DeleteSupervisionDocument`، `ArchiveSupervisionDocument` |
| الزيارات الميدانية | `ViewSupervisionVisits`، `CreateSupervisionVisit`، `EditSupervisionVisit`، `DeleteSupervisionVisit`، `EnterSupervisionVisitResults` |
| حصر الكميات | `ViewSupervisionQuantities`، `CreateSupervisionQuantityReport`، `EditSupervisionQuantityReport`، `DeleteSupervisionQuantityReport` |
| مطابقة المواد | `ViewSupervisionMaterials`، `CreateSupervisionMaterialReport`، `EditSupervisionMaterialReport`، `DeleteSupervisionMaterialReport` |

- دور «مهندس ميداني» يكفيه `EnterSupervisionVisitResults` مع `ViewNotifications`.
- صلاحية الإضافة لا تكفي وحدها: اختيار العقد في النموذج يحتاج `ViewSupervisionContracts`، واختيار المشروع في نموذج الوثيقة يحتاج `ViewSupervisionProjects`.

## 13. ما ليس في هذه المرحلة

- الكشوف والمخالصات: تنتظر نماذجها الورقية من الفرع. أوامر التغيير وملاحقها والإنذارات بُنيت: `FRONTEND_BRIEF_SUPERVISION_CONTRACT_CHANGES.md`.
- الاستلام المؤقت والنهائي والضمان: المرحلة 3 (بُنيت). المناقصات والعروض: المرحلة 4.
- تقارير الإشراف في مركز التقارير.
- التوقيع الإلكتروني على هذه الوثائق: غير مطلوب، فالأصل ورقي وصورته الموقّعة هي المرجع. ما يُوقَّع إلكترونياً هو وثائق الإدارة في المرحلة 3.
