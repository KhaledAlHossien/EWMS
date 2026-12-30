# موجز للواجهة: فرع الإشراف الهندسي — المرحلة 5: المتابعة (2026-12-29)

التعديل في الخادم فقط، وفوق المراحل 1 إلى 4 (`docs/FRONTEND_BRIEF_SUPERVISION_STAGE1.md` … `…STAGE4.md`). اسم الـ migration هو `Engineering_Supervision_Stage5`. لا يتغيّر فيها أي حقل قائم، فالصفحات الحالية تبقى تعمل.

## 1. ماذا تضيف

- **لوحة رئيس قسم التعاقد:** أين تقف العمليات والعقود **الآن**، وما تعثر منها وعند من، والمواعيد القادمة، والتأمينات المحجوزة.
- **المؤشرات:** أرقام القسم في **فترة** مقارنةً بالفترة التي قبلها.
- **12 تقريراً** في مركز التقارير القائم، بلا أي صفحة جديدة.

| الصفحة | المسار المقترح | تظهر لمن يملك |
|---|---|---|
| لوحة التعاقد | `/supervision/contracting` | `ViewSupervisionContractingDashboard` |
| المعاملات المنتظرة | `/supervision/waiting`، أو قسم في اللوحة | `ViewSupervisionContractingDashboard` |
| مؤشرات التعاقد | `/supervision/indicators` | `ViewSupervisionIndicators` |

كلها ضمن فرع المستخدم. و`branchId` لمن يرى المؤسسة كلها وحده: فارغ = كل الفروع. إرسال فرع آخر من غيره يعيد 403.

## 2. اللوحة — `GET api/SupervisionDashboards/Contracting?branchId=&days=30`

`days` مدى المواعيد القادمة، من 1 إلى 365.

| الحقل | ما فيه |
|---|---|
| `tenders`، `tendersTotal` | العمليات المفتوحة في كل خطوة `{status, statusName, count}`، ومنها الخطوات الفارغة (`0`) |
| `contracts`، `contractsTotal` | العقود قبل المباشرة: قيد الإعداد، بانتظار التصديق، بانتظار المباشرة |
| `waitingTotal`، `lateTotal` | كل ما ينتظر خطوة من أحد، وما تأخر منه عن المهلة |
| `waitingSteps` | المنتظر بحسب الخطوة `{step, stepName, count, late}` |
| `stalled` | أقدم 10 متأخرة (القسم 3). الباقي في صفحة المنتظر بـ`lateOnly=true` |
| `deadlines`، `deadlinesTotal`، `overdueDeadlines` | العدّ التنازلي (القسم 4) |
| `guarantees` | التأمينات المحجوزة لكل نوع وعملة (القسم 5) |

- `status` في `tenders` هو نفسه في `SupervisionTenders/GetAll?status=`، فاجعل كل خطوة رابطاً إلى القائمة. و`contracts` كذلك.
- اقتراح الترتيب من الأعلى: أربع بطاقات (عمليات مفتوحة، عقود قبل المباشرة، متأخرة، مواعيد فاتت)، ثم شريط الخطوات، ثم المتعثر، ثم المواعيد، ثم التأمينات. كل قسم بعرض الصفحة.
- **التحديث اللحظي:** الموضوع `supervision` بلا مفاتيح، فأي تغيير يعيد التحميل.

## 3. المعاملات المنتظرة — `GET api/SupervisionDashboards/Waiting`

الفلاتر: `projectId`، `step`، `lateOnly`، `branchId`، والترقيم `page` و`pageSize` (20). الأقدم أولاً.

سطر واحد لكل عملية تعاقد، أو عقد لم يُباشَر، أو وثيقة تنتظر توقيعاً:

```json
{
  "entityType": 10, "entityId": 4, "number": "TN-26-0004", "title": "أعمال العزل والتشطيب",
  "branchId": 6, "branchName": "الإشراف الهندسي",
  "projectId": 7, "projectCode": "0-26-R-1450", "projectName": "ترميم مدرسة",
  "tenderId": 4, "contractId": null, "contractorName": null,
  "documentId": 912, "documentKind": 62, "documentKindName": "محضر جلسة فض العروض", "documentNumber": "TS-26-0003",
  "step": 14, "stepName": "التوقيع", "since": "2026-12-17T10:20:00", "days": 12, "targetDays": 7, "isLate": true,
  "responsible": [ { "userId": 61, "name": "…", "capacity": "قسم العقود" } ], "responsibleTotal": 1
}
```

- **`responsible` من ينتظرهم السطر:** حتى 5 أسماء، والعدد الكامل في `responsibleTotal`. و`capacity` صفة التوقيع أو العضوية، وهي `null` لمن تنتظره الخطوة بصلاحيته.
- **`responsible` فارغة = لا أحد في الفرع يملك صلاحية هذه الخطوة.** اعرضها تنبيهاً: «لا أحد يملك هذه الصلاحية».
- **الرابط** من `entityType`: `10` صفحة العملية، `2` صفحة العقد، `9` صفحة الوثيقة بحسب `documentKind` (جدولا المرحلتين 3 و4). وإن وُجد `documentId` في سطر عملية فأضف رابطاً إليها.
- ما يسير في مدته لا يظهر: تقديم ما زال مفتوحاً، ومهلة اعتراض لم تنتهِ. ولا تظهر معاملات مشروع معلّق.
- **`targetDays` المهلة من إعدادات الفرع** (القسم 7)، والمتأخر ما زاد عليها بأيام التقويم.

`step` من `SupervisionLookups/Enums` بالمفتاح `waitingStep`، وبترتيبه هناك لا بالرقم: `15` استكمال الطلب، `1` اعتماد الطلب، `2` الإعلان، `3` بدء الفتح، `4` التقييم والمحضر، `5` التظلمات، `6` فتح المالي، `7` كتاب الترسية، `8` الإخطار، `9` إنشاء العقد، `10` توقيعه، `11` تصديقه، `12` المباشرة، `13` إكمال وثيقة عند من أعدّها، `14` التوقيع.

## 4. المواعيد

`deadlines` في اللوحة، حتى 50 فائتاً ثم حتى 50 قادماً، والعدد الكامل في `deadlinesTotal`:

```json
{ "kind": 3, "kindName": "مهلة الفائز لاستكمال التعاقد", "entityType": 10, "entityId": 4, "number": "TN-26-0004", "title": "…",
  "projectId": 7, "projectCode": "…", "projectName": "…", "dueDate": "2027-01-08T00:00:00", "daysLeft": 10, "isOverdue": false }
```

- `kind` (المفتاح `deadlineKind`): `1` نهاية التقديم، `2` نهاية الاعتراض، `3` مهلة الفائز، `4` نهاية التزام العارضين، `5` نهاية مدة لجنة الفض، `6` انتهاء كفالة.
- **ما فات موعده يبقى ظاهراً مهما قدُم** حتى يُعالَج، وهو أول القائمة. اعتمد `isOverdue` لا `daysLeft`: نهاية التقديم تُحسب بساعتها، فقد تأتي `daysLeft=0` و`isOverdue=true`.
- `entityType`: `10` العملية، `4` الكفالة، `9` قرار اللجنة. ولجنة الفض بلا مشروع (`projectId=null`).

## 5. التأمينات المحجوزة

سطر لكل نوع وعملة، وفيه أربعة أزواج عدد ومبلغ:

| الحقلان | المعنى |
|---|---|
| `heldCount`، `heldAmount` | كل المحجوز |
| `expiringCount`، `expiringAmount` | تنتهي خلال `days` |
| `expiredCount`، `expiredAmount` | انتهت مدتها وما زالت لازمة |
| `releasableCount`، `releasableAmount` | انتهت الحاجة إليها ولم يُفرج عنها |

لا تجمع مبالغ عملتين.

## 6. المؤشرات — `GET api/SupervisionDashboards/Indicators`

| الفلتر | |
|---|---|
| `from`، `to` | أول يوم وآخر يوم، معاً. فارغان = الشهر الحالي. أقصاها خمس سنوات |
| `projectId`، `path`، `contractorId`، `requestingParty` | اختيارية. خيارات الأخير من `GET SupervisionDashboards/RequestingParties?branchId=` |
| `branchId` | لنظرة المؤسسة |

```json
{
  "from": "2026-12-01T00:00:00", "to": "2026-12-31T00:00:00", "previousFrom": "2026-11-01T00:00:00", "previousTo": "2026-11-30T00:00:00",
  "branchId": 6, "branchName": "الإشراف الهندسي",
  "sections": [ { "key": "tenders", "title": "الطرح والعروض", "indicators": [
    { "key": "announced", "label": "عمليات أُعلن عنها", "unit": "count", "currency": null, "currencyName": null,
      "value": 8, "previous": 5, "changePercent": 60, "isSnapshot": false, "higherIsBetter": null,
      "items": [ { "label": "متعدد المراحل بثلاثة مغلفات", "value": 3, "previous": 1 } ] } ] } ]
}
```

- **الأقسام والمؤشرات ونصوصها كلها من الخادم.** ارسم ما يأتي ولا تكتب قائمة ثابتة: بعضها يغيب بحسب الصلاحية والفلتر.
- الأقسام الخمسة: `tenders` الطرح والعروض، `contracts` العقود، `contractors` المقاولون والتأمينات، `documents` الوثائق والتظلمات، `performance` الأداء.
- **الفترة السابقة:** الأشهر الكاملة تُقارن بعددها من الأشهر (شهر، ربع، سنة)، وغيرها بعدد أيامها. اكتبها تحت العنوان من `previousFrom` و`previousTo`.
- **`isSnapshot=true` رقم الآن، لا يتبع الفترة:** `previous` و`changePercent` فارغان. اكتب بجانبه «الآن».
- **`higherIsBetter`** للون السهم: `true` الزيادة جيدة، `false` سيئة، و`null` بلا لون.
- `changePercent=null` لأن السابقة صفر أو بلا بيانات. لا تكتب «0%».
- `value=null` في المتوسطات تعني لا بيانات: اكتب «—».
- **`unit`:** `count` عدد، `amount` مبلغ (مع `currencyName`)، `percent` نسبة مئوية، `days` متوسط أيام. المفتاح نفسه قد يتكرر بعملتين، فاجعل هوية البطاقة `key` مع `currency`.
- `items` تفصيل الرقم، ويصلح لأعمدة أفقية. ومجموعها يساوي `value`، عدا «وثائق أُعيدت للاستكمال» فتفصيلها طرفا النسبة.
- «التوفير عن الكلفة التقديرية» و«عن السعر السري» لمن يملك رؤية كل منهما، والسالب تجاوز.

## 7. ما زاد في الصفحات السابقة

- **إعلان الفشل والإلغاء:** `PUT SupervisionTenders/Fail/{id}` و`Cancel/{id}` يقبلان `cause` اختيارياً: `{reason, cause, rowVersion}`. خياراته من المفتاح `tenderClosingCause`: `1` لم يصل عرض، `2` عرض وحيد، `3` لم ينجح أي عرض، `4` الأسعار أعلى من المقبول، `5` المصلحة العامة أو انتفاء الحاجة، `6` سبب آخر. أضف قائمة اختيار فوق نص السبب. وإن لم يُرسل صنّف الخادم الفشل من عدد العروض، والإلغاء «سبب آخر».
- **العملية:** `closingCause` و`closingCauseName` بجانب `closingReason`، و`statusSince`.
- **العقد:** `statusSince`. اكتب بهما «في هذه الحالة منذ …».
- **إعدادات الإشراف:** `contracting.stepTargetDays` «مهلة كل خطوة بالأيام» من 1 إلى 90، ومبدئياً 7. فارغة عند الحفظ = بلا تغيير.
- **القوائم الثابتة:** `tenderClosingCause`، `waitingStep`، `deadlineKind`.

العمليات والعقود التي سبقت هذا التحديث يُحسب `statusSince` لها من آخر تعديل، وما أُغلق منها سببه «سبب آخر».

## 8. التقارير

12 تقريراً في مجموعة «الإشراف الهندسي»، بصفحات مركز التقارير نفسها: الفلاتر والمعاينة وExcel والطباعة والسجل. **لا عمل فيها للواجهة** سوى الصلاحيات (القسم 9).

| `key` | التقرير |
|---|---|
| `supervision-indicators` | مؤشرات التعاقد في فترة (الفترة إلزامية) |
| `supervision-stalled` | المعاملات المتعثرة: عند من ومنذ متى |
| `supervision-tenders` | سجل عمليات التعاقد |
| `supervision-bids` | عروض المتقدمين |
| `supervision-contractors` | سجل المقاولين وأداؤهم |
| `supervision-guarantees` | التأمينات والكفالات |
| `supervision-projects` | حالة مشاريع الإشراف |
| `supervision-contracts` | سجل العقود ومتابعة تنفيذها |
| `supervision-penalties` | التأخير وغراماته |
| `supervision-visits` | الزيارات الميدانية |
| `supervision-findings` | ملاحظات الإشراف ومعالجتها |
| `supervision-documents` | سجل الوثائق |

- اقتراح: زر «تصدير» في اللوحة يفتح `/reports/supervision-stalled`، وفي المؤشرات يفتح `/reports/supervision-indicators?from=&to=` بفترة الصفحة.
- أعمدة بعض التقارير تتبع صلاحيات المستخدم: الإنجاز والزيارات والملاحظات لمن يرى مصادرها، والكلفة التقديرية والسعر السري لمن يراهما.
- قد يأتي عمودا مبلغ، واحد لكل عملة، ولكل منهما مجموعه.

## 9. صفحة الأدوار

14 صلاحية جديدة. عند أول تشغيل تُعطى لـ SuperAdmin وحده.

| القسم | المجموعة | الصلاحيات |
|---|---|---|
| الإشراف الهندسي | المتابعة | `ViewSupervisionContractingDashboard`، `ViewSupervisionIndicators` |
| التقارير | الإشراف الهندسي | `ExportSupervisionIndicatorsReport`، `ExportSupervisionStalledReport`، `ExportSupervisionTendersReport`، `ExportSupervisionBidsReport`، `ExportSupervisionContractsReport`، `ExportSupervisionGuaranteesReport`، `ExportSupervisionContractorsReport`، `ExportSupervisionPenaltiesReport`، `ExportSupervisionDocumentsReport`، `ExportSupervisionProjectsReport`، `ExportSupervisionVisitsReport`، `ExportSupervisionFindingsReport` |

- أضف صلاحيات التقارير إلى `REPORT_ACCESS` في `access.ts`، وإلا لم يظهر رابط «التقارير» لمن لا يملك غيرها.
- صلاحية التقرير تكفي وحدها لفتحه، ولا تحتاج صلاحية عرض صفحته. تقرير الوثائق مستثنى: يعرض الأنواع التي يملك المستخدم عرضها، ومن لا يملك شيئاً منها يجده فارغاً.

## 10. ما ليس في هذه المرحلة

- **إرسال التقارير دورياً وحدها:** مركز التقارير لا يجدول. يُسحب التقرير بفترته عند الحاجة.
- **الكشوف:** لم يصل نموذجها، فلا مؤشر لها ولا تقرير. ملاحق العقود وأوامر التغيير والإنذارات أُضيفت مع مؤشراتها وتقريريها: `FRONTEND_BRIEF_SUPERVISION_CONTRACT_CHANGES.md`.
- **سجل المعاملات وفق القانون 2 لعام 2022:** ينتظر نموذجه.
