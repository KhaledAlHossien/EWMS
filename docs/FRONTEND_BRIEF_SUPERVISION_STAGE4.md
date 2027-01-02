# موجز للواجهة: فرع الإشراف الهندسي — المرحلة 4: التعاقد (2026-12-29)

التعديل في الخادم فقط، وفوق المراحل 1 و2 و3 (`docs/FRONTEND_BRIEF_SUPERVISION_STAGE1.md` و`…STAGE2.md` و`…STAGE3.md`). اسم الـ migration هو `Engineering_Supervision_Stage4`.

**انتبه أولاً إلى القسم 14:** حقول كانت دائماً موجودة صارت تأتي `null` أحياناً (مشروع الوثيقة، وعقد الكفالة). الصفحات القديمة تحتاج هذا التعديل ولو لم تُبنَ صفحات التعاقد بعد.

## 1. ماذا تفعل هذه المرحلة

تبدأ بطلب تعاقد لمشروع إشراف، وتنتهي بعقد مُلئ من سعر الفائز. وهي اختيارية: إضافة العقد مباشرة بقيت كما هي.

```
طلب (مسودة) ─▶ اعتماد ─▶ إعلان ─▶ استلام العروض ─▶ بدء الفتح
                                                        │
   ┌────────────────────────────────────────────────────┤
   │ المسار 1: شراء مباشر                                │
   │   المالي                                            │
   │ المسار 2: مناقصة أو عروض أسعار (مغلفان)              │
   │   الوثائق ─▶ محضر ─▶ المالي                          │
   │ المسار 3: متعدد المراحل (ثلاثة مغلفات)               │
   │   الوثائق ─▶ محضر ─▶ الفني ─▶ محضر ─▶ [اعتراض] ─▶ المالي │
   └────────────────────────────────────────────────────┤
                                                        ▼
      أسعار العروض ─▶ محضر الجلسة المالية ─▶ كتاب الاعتماد ─▶ إخطار الفائز ─▶ العقد
```

في أي وقت قبل العقد: إعلان الفشل أو الإلغاء بسبب، ثم **إعادة الطرح** بعملية جديدة.

## 2. الصفحات المقترحة

| الصفحة | المسار المقترح | تظهر لمن يملك |
|---|---|---|
| عمليات التعاقد | `/supervision/tenders` و`/:id` | `ViewSupervisionTenders` |
| عرض مقاول | `/supervision/bids/:id`، أو درج فوق صفحة العملية | `ViewSupervisionTenders` |
| محاضر الفض | `/supervision/tender-sessions` و`/:id` | `ViewSupervisionTenders` |
| كتب الاعتماد | `/supervision/tender-awards` و`/:id` | `ViewSupervisionTenders` |
| التظلمات | `/supervision/complaints`، وتبويب في صفحة العملية | `ViewSupervisionTenders` |

- **صفحة العملية هي مركز العمل كله.** اقتراح تبويباتها: البيانات والشروط، البنود، المعايير، العروض، المحاضر والكتب، التظلمات، المرفقات. وفي أعلاها شريط الخطوات والأزرار (القسم 4).
- من يوقّع قد لا يملك `ViewSupervisionTenders`. اسمح بصفحتي تفاصيل المحضر وكتاب الاعتماد لمن يملك أي `SignSupervisionAs…` أيضاً، والخادم يقرر (403).

### أي صفحة لأي نوع

تُضاف إلى جدول المرحلة 3 (لـ«بانتظار توقيعي» والإشعارات وقائمة الوثائق):

| `kind` | الوثيقة | الصفحة | API |
|---|---|---|---|
| 60 | قرار لجنة الفض الفنية | الوثائق | `SupervisionDocuments` |
| 61 | قرار لجنة الفض المالية | الوثائق | `SupervisionDocuments` |
| 62 | محضر جلسة فض | محاضر الفض | `SupervisionTenderSessions` |
| 63 | كتاب اعتماد الترسية | كتب الاعتماد | `SupervisionTenderAwards` |
| 64 | إخطار الفائز بالترسية | الوثائق | `SupervisionDocuments` |

## 3. طلب التعاقد — `api/SupervisionTenders`

`GET GetAll`: `search`، `status`، `path`، `active` (ما لم ينتهِ أمره)، `branchId`، `projectId`، `contractorId`، والترقيم. `GET Get/{id}` يعيد العملية كاملة ببنودها ومعاييرها وعروضها ومحاضرها.

`GET Defaults?projectId=&path=` ما يبدأ به النموذج: الشروط من إعدادات الفرع، والمعايير (`criteria`)، ومعيار «المعدات والآليات» الذي يُضاف عند الحاجة (`optionalCriteria`). اطلبه عند اختيار المشروع والمسار، وأعد طلبه إن تغيّر المسار.

```json
{
  "projectId": 7,
  "title": "أعمال العزل والتشطيب",
  "path": 2,
  "requestingParty": "إدارة المشاريع",
  "justification": "استكمال أعمال المرحلة الأولى",
  "budgetLine": "بند 4/2",
  "reservationNumber": "ح-118",
  "reservedAmount": 120000,
  "currency": 1,
  "estimatedValue": 110000,
  "maxDurationDays": 90,
  "initialGuaranteeAmount": 2000,
  "offerValidityDays": 30,
  "terms": { "dailyPenaltyPercent": 1, "penaltyDoublesEveryDays": null, "penaltyCapPercent": 20, "maxDelayDays": null,
             "finalGuaranteePercent": 10, "retentionPercent": 15, "changeLimitPercent": 25, "warrantyMonths": 12 },
  "paymentTerms": null,
  "docsPassScore": 60,
  "technicalPassScore": null,
  "technicalWeightPercent": null,
  "items": [ { "boqItemId": 301, "quantity": 120 } ],
  "criteria": [ { "phase": 1, "title": "السجل التجاري", "maxScore": 10, "isMandatory": true } ],
  "rowVersion": null
}
```

- **`path`:** `1` شراء مباشر أو تراضٍ، `2` مناقصة أو عروض أسعار، `3` متعدد المراحل.
- للمسار `1` أخفِ المعايير وحدود النجاح. وللمسار `2` أخفِ الفني (`technicalPassScore`، `technicalWeightPercent`، ومعايير `phase=2`).
- **`items`** من النسخة المعمول بها من جدول الكميات، كله أو جزء منه. فارغة تعني أن العروض بسعر إجمالي فقط.
- في التعديل `null` في `items` أو `criteria` تعني بلا تغيير، والقائمة المرسلة تحل محل القديمة. وفي الإضافة `criteria=null` تأخذ المعايير المبدئية.
- **الكلفة التقديرية والسعر السري:** `estimatedValue` تأتي `null` لمن لا يملك `ViewSupervisionEstimatedPrices` ويُهمل ما يرسله. و`secretValue` لمن يملك رؤيته أو تحديده، وغيره يعرف من `hasSecretValue` أنه حُدّد فقط. لا تكتب «غير محدد» حين تكون `null` و`hasSecretValue=true`.
- `approvalProblem` ما ينقص المسودة لاعتمادها. اعرضه بجانب زر «اعتماد» معطّل.

## 4. دورة العملية

| `status` | الاسم | ما يحدث فيها |
|---|---|---|
| `1` | مسودة طلب | تُعدَّل وتُحذف وتُعتمد |
| `2` | معتمدة للإعلان | تُعلن، أو تُعاد إلى مسودة بسبب |
| `3` | استلام العروض | تُسجَّل العروض، ويُمدَّد التقديم |
| `4` | فتح الوثائق والتأهيل | تُقيَّم الوثائق ثم محضرها |
| `5` | التقييم الفني | المسار `3` وحده |
| `6` | مهلة الاعتراض | المسار `3` إن فُعّلت المهلة في الإعدادات |
| `7` | فتح المالي والتنسيب | الأسعار، ثم المحضر، ثم كتاب الاعتماد |
| `8` | مرساة بانتظار العقد | الإخطار، ثم العقد |
| `9` | وُقّع عقدها | انتهت |
| `10`، `11` | فاشلة، ملغاة | السبب في `closingReason`، ويمكن إعادة طرحها |

الخطوات `5` و`6` لا تخص كل المسارات، فابنِ الشريط بحسب `path`.

| الزر | العَلَم | الطلب |
|---|---|---|
| تعديل، حذف | `canEdit`، `canDelete` | `PUT Update/{id}`، `DELETE Delete/{id}` |
| اعتماد للإعلان | `canApprove` | `PUT Approve/{id}` `{rowVersion}` |
| إعادة إلى مسودة | `canReturnToDraft` | `PUT ReturnToDraft/{id}` `{reason, rowVersion}` |
| تسجيل الإعلان | `canAnnounce` | `PUT Announce/{id}` |
| تمديد التقديم | `canExtend` | `PUT Extend/{id}` `{closesAt, reason, rowVersion}` |
| تحديد السعر السري | `canSetSecretValue` | `PUT SecretValue/{id}` `{value, rowVersion}`، و`null` يمسحه |
| إضافة عرض | `canReceiveBids` | `POST SupervisionBids/Create` |
| بدء فتح العروض | `canStartOpening` | `PUT StartOpening/{id}` `{rowVersion}` |
| فتح المالي (بعد مهلة الاعتراض) | `canOpenFinancial` | `PUT OpenFinancial/{id}` `{rowVersion}` |
| محضر الجلسة | `canAddSession` | `POST SupervisionTenderSessions/Create` |
| كتاب الاعتماد | `canAddAward` | `POST SupervisionTenderAwards/Create` |
| إخطار الفائز | `canAddNotice` | `POST SupervisionDocuments/Create` بـ`kind=64` |
| إنشاء العقد | `canCreateContract` | `POST CreateContract/{id}` `{usdToSypRate, rowVersion}`، يعيد **العقد**. السعر اختياري ولعملية بالدولار فقط |
| انسحب الفائز | `canRecordWinnerWithdrawal` | `PUT WinnerWithdrew/{id}` `{reason, rowVersion}` |
| إعلان الفشل، إلغاء | `canFail`، `canCancel` | `PUT Fail/{id}`، `PUT Cancel/{id}` `{reason, rowVersion}` |
| إعادة الطرح | `canRetender` | `POST Retender/{id}` `{rowVersion}`، يعيد **العملية الجديدة** |
| تظلم | `canAddComplaint` | `POST SupervisionComplaints/Create` |

- **`canAddSession` رقم لا علم:** `1` الوثائق، `2` الفني، `3` المالي، و`null` لا شيء الآن. اكتب به اسم الزر: «محضر فتح الوثائق».
- `rowVersion` العملية يتغير مع كل تغيير في عروضها ومحاضرها. أعد تحميل الصفحة بعد كل عمل فيها.
- `warnings` تنبيهات لا تمنع: مدة أقصر من المعتاد، عرض وحيد، عروض انتهى التزامها، أسعار أعلى من التقدير، مهلة فائز انتهت، تظلمات لم يُبتّ فيها.
- `previousTenderId` و`nextTenderId` رابطان بين العملية وإعادة طرحها، و`attempt` رقم الطرح.

### نموذج الإعلان

```json
{ "announcementNumber": "14/2026", "opensAt": "2027-01-02T09:00:00", "closesAt": "2027-01-17T14:00:00",
  "receivingPlace": "ديوان الإدارة", "shortPeriodReason": null, "rowVersion": "…" }
```

المدة الأقصر من `minAnnouncementDays` (من `SupervisionTenders/Get`، وهي `0` للمسار `1`) تحتاج `shortPeriodReason`. أظهر الحقل حين تقصر المدة.

## 5. سجل استلام العروض — `api/SupervisionBids`

```json
{ "tenderId": 4, "contractorId": 18, "receivedAt": "2027-01-10T11:20:00", "deliveredBy": "مندوب الشركة", "notes": null }
```

- `receivedAt` فارغ عند الإضافة = الآن. ما استُلم خلال المدة يُسجَّل ولو بعد انتهائها، حتى يبدأ الفتح.
- عرض واحد لكل مقاول. والمقاول الموقوف أو المحروم لا يُقبل عرضه.
- **الانسحاب:** `PUT Withdraw/{id}` `{withdraw: true, reason, rowVersion}` مع `canWithdraw`، والتراجع عنه `withdraw: false` مع `canUndoWithdraw`.
- **التأمين الأولي** كفالة عادية: `POST SupervisionGuarantees/Create` بـ`bidId` بدل `contractId` (العَلَم `canAddGuarantee`). `guaranteeHeld` المحجوز، و`guaranteeExempt` معفى منه.
- **الملفات:** `SupervisionAttachments` بنوع المالك `11` للعرض و`10` للعملية (العَلَم `canAttach`).

| `status` | الاسم |
|---|---|
| `1` | مستلم |
| `2`، `3` | مؤهل، مستبعد (بالوثائق) |
| `4`، `5` | ناجح فنياً، راسب فنياً |
| `6`، `7`، `8` | مرسى عليه، احتياط، غير فائز |
| `9` | منسحب |

سبب `3` و`5` و`9` في `exclusionReason`.

## 6. تقييم الوثائق والفني

`PUT EvaluateDocuments/{id}` مع `canEvaluateDocuments`، و`PUT EvaluateTechnical/{id}` مع `canEvaluateTechnical`:

```json
{
  "scores": [ { "criterionId": 90, "score": 25, "note": "ثلاثة مشاريع مماثلة" } ],
  "exclusionReason": null,
  "answers": [ { "itemId": 1, "isAvailable": true, "note": null } ],
  "rowVersion": "…"
}
```

- **المستخدم يكتب العلامات، والخادم يقرر النتيجة.** يُستبعد العرض إن كان صفراً في معيار `isMandatory`، أو نقص تأمينه الأولي، أو نزل مجموعه عن الحد. اعرض `statusName` و`exclusionReason` من الرد.
- `exclusionReason` تكتبه اللجنة لتستبعد عرضاً ولو نجحت علامته. ومعه تجوز العلامات ناقصة.
- شاشة الإدخال من `Get/{id}` للعرض: `scores` كل المعايير ومعها علاماتها (`null` لم تُقيَّم). اعرض مجموعها الحي أمام حد النجاح.
- `answers` بطاقة متطلبات المقاول (9 بنود، في `checklist`)، مع الوثائق وحدها. `null` بلا تغيير.
- إعادة التقييم مسموحة حتى يُرسل محضر المرحلة للتوقيع.

## 7. أسعار العروض

من الحالة `7` فقط، وللعروض التي وصلت إليها. `PUT Price/{id}` مع `canEnterPrice`:

```json
{ "price": 98500, "durationDays": 75, "offerNotes": null, "items": [ { "boqItemId": 301, "unitPrice": 12.5 } ], "rowVersion": "…" }
```

- **أسعار البنود كلها أو لا شيء.** إن تُرك `price` فارغاً صار مجموعها. وإن كُتب بقي هو المعتمد ولو خالف المجموع، مع تنبيه.
- نموذج فارغ كله يمسح السعر.
- **Excel:** `GET SupervisionTenders/ExportItems/{id}` ملف البنود المطروحة (يصلح أيضاً لإرساله إلى المقاولين)، ثم `POST ImportPrices/{id}?dryRun=true|false`. معاينة ثم حفظ كاستيراد بنود العقد، والرد بالشكل نفسه.
- **المقارنة** في `bids` العملية: `rank`، `price`، `financialPercent`، وللمسار `3` معها `technicalPercent` و`finalPercent`. و`percentOfSecret` و`percentOfEstimate` لمن يراهما.
- الترتيب بالأرخص، وفي المسار `3` بالنتيجة الموزونة. المتساويان برتبة واحدة.
- إدخال أول سعر يُقفل السعر السري، ويمنع إعادة محضر الوثائق أو الفني إلى مسودة. نبّه قبل أول سعر.

## 8. قرارا لجنتي الفض (60 و61) — `api/SupervisionDocuments`

```json
{ "kind": 60, "source": 1, "documentDate": "2027-01-02", "validUntil": null, "paperNumber": "77/ق",
  "members": [ { "userId": 61, "role": 1 }, { "userId": 62, "role": 2 }, { "userId": 63, "role": 3 } ] }
```

- **لا مشروع لهما ولا عقد:** اللجنة تعمل على كل عمليات الفرع. فلا ترسل `projectId`. و`branchId` لمن يرى المؤسسة كلها فقط.
- `validUntil` فارغ = مدة اللجان من الإعدادات (3 أشهر مبدئياً).
- **الأدوار:** `1` رئيس، `2` عضو، `3` منظم الجلسات (يحضر ولا يوقّع). و`4` عضو متمم، للمحضر وحده.
- من يصوّت في إحدى اللجنتين لا يصوّت في الأخرى، والرسالة تسمّيه. منظم الجلسات مستثنى.
- اللجان العاملة الآن: `GET GetAll?kind=60&validNow=true`.

## 9. محضر جلسة الفض (62) — `api/SupervisionTenderSessions`

```json
{
  "tenderId": 4,
  "documentDate": "2027-01-18",
  "committeeDocumentId": null,
  "heldAt": "2027-01-18T10:00:00",
  "place": "قاعة الاجتماعات",
  "observerName": null,
  "countMatches": true, "noBanned": true, "noKinship": true,
  "recommendedBidId": null,
  "isUnanimous": null,
  "openedInOrder": null, "pricesVerified": null,
  "members": null,
  "summary": null,
  "rowVersion": null
}
```

- المرحلة يحددها الخادم من حالة العملية، و`committeeDocumentId=null` يأخذ آخر لجنة سارية. وقائمة لجان المرحلة من `SupervisionTenderSessions/Committees/{tenderId}`.
- **الإقرارات الثلاثة:** إن كان أحدها `false` لزم `summary`.
- **إقرارا المالية (2027-01-02):** `openedInOrder` (فُضّت العروض بالتسلسل وأشّر رئيس اللجنة على المفتوح منها) و`pricesVerified` (تحققت اللجنة من النتائج الحسابية). في الحفظ وفي الرد، في القائمة والتفاصيل:
  - `null` = لم تُسأل اللجنة: لا يمنع الإرسال، ولا يُطبع عنه شيء. كل المحاضر السابقة كذلك.
  - `false` يلزم معه `summary` كالإقرارات الثلاثة، وبالرسالة نفسها في `submitBlockedReason`.
  - في جلستي الوثائق والفني يعودان `null` مهما أُرسل.
  - **التعديل يحفظ ما أُرسل:** طلب حفظ بلا الحقلين يعيدهما `null`، فأرسلهما دائماً مع بقية الحقول.
- **للمالية وحدها:** `recommendedBidId` و`isUnanimous`. ترك `recommendedBidId` فارغاً يعني أن اللجنة **توصي بإعلان الفشل**، ويلزم معه `summary`. اجعله خياراً صريحاً في النموذج لا حقلاً منسياً.
- `bids` في التفاصيل جدول نتائج العروض في هذه المرحلة، للعرض والطباعة. بعد الأرشفة يبقى كما كان يوم الاعتماد.
- لا يُرسل للتوقيع وفي مرحلته عرض بلا نتيجة أو بلا سعر (`submitBlockedReason`).
- **التوقيع:** أعضاء اللجنة ← العقود ← رئيس الفرع. وبآخر توقيع تنتقل العملية وحدها إلى الخطوة التالية.

## 10. كتاب الاعتماد (63) وإخطار الترسية (64)

**كتاب الاعتماد** — `api/SupervisionTenderAwards`، بعد أرشفة المحضر المالي:

```json
{ "tenderId": 4, "documentDate": "2027-01-20", "bidId": null, "reserveBidId": 33, "value": null, "durationDays": null, "summary": null }
```

- `null` في `bidId` = ما أوصى به المحضر، وفي `value` و`durationDays` = سعر العرض ومدته. القيمة لا تزيد على سعر العرض، وتجوز أقل بالتفاوض.
- اختيار غير الموصى به يحتاج سبباً في `summary` (`isRecommended=false`).
- التوقيع كالمحضر. وعند أرشفته يصير الفائز `6` والاحتياط `7` والباقون `8`، والعملية `8`.

**إخطار الفائز** — `SupervisionDocuments/Create` بـ`kind=64` و`tenderId` و`validUntil` (آخر يوم لاستكمال التعاقد، إلزامي) وبلا `projectId`. يوقّعه العقود ثم رئيس الفرع. ومنه يأتي `awardDeadline` في العملية.

كتاب واحد وإخطار واحد غير مؤرشفين لكل عملية: إن وُجدت مسودة فعدّلها.

**إن انسحب الفائز** (`WinnerWithdrew`) تعود العملية إلى `7` بلا جلسة جديدة: كتاب اعتماد جديد للاحتياط أو لغيره بسبب في `summary`، أو إعلان الفشل. وكتاب الفائز السابق يبقى سجلاً.

### التراجع عن وثيقة مؤرشفة

`PUT SupervisionDocuments/ReturnToDraft/{id}` بسبب، كما في المرحلة 3، من الأخيرة إلى الأولى:

- المحضر يعيد العملية إلى مرحلته، ما لم يُدخل سعر (للوثائق والفني) أو يُبنَ عليه كتاب اعتماد.
- كتاب الاعتماد يعيد العروض تتنافس والعملية إلى `7`، ما لم يُنشأ عقد أو يُرسل إخطار.
- الإخطار يمسح مهلة الفائز.

## 11. العقد من الترسية وبطاقة التحقق

- `POST SupervisionTenders/CreateContract/{id}` ينشئ عقداً قيد الإعداد بمقاوله وقيمته وشروطه وبنوده بأسعار الفائز. افتح صفحته بعده.
- في العقد: `tenderId` و`tenderNumber` رابط إلى العملية. **المقاول لا يتغير** في عقد من ترسية، فعطّل حقله.
- إن كان العرض بسعر إجمالي وللعملية بنود، دخلت البنود بسعر صفر، ولا يُوقَّع العقد قبل تسعيرها أو حذفها.
- توقيع العقد يُنهي العملية (`9`). وإعادته إلى الإعداد أو إلغاؤه يعيدها إلى `8`.
- **بطاقة التحقق قبل التوقيع** (10 بنود، لكل عقد ولو أُضيف مباشرة): `GET SupervisionContracts/Checklist/{id}` و`PUT` على المسار نفسه `{answers: [{itemId, isAvailable, note}], rowVersion}`. أرسل الإجابات كلها، فما غاب عنها يعود «لم يُفحص». `missing` عدد ما ينقص، وينبّه في نافذة التوقيع ولا يمنعه.

## 12. التظلمات — `api/SupervisionComplaints`

`GET GetAll` بالفلاتر `search`، `decision`، `tenderId`، `projectId`، `contractorId`، `branchId`.

- `POST Create` `{tenderId, contractorId, filedAt, text}` لمقاول قدّم عرضاً في العملية. يُعدَّل ويُحذف قبل البت (`canEdit`، `canDelete`).
- `PUT Decide/{id}` `{decision, note, decidedAt, rowVersion}` مع `canDecide`: `2` مقبول، `3` مرفوض، و`1` تراجع عن القرار. الملاحظة إلزامية.
- **قبول التظلم لا يغيّر نتيجة العرض وحده.** إن لزم تغيير، يُعاد المحضر إلى مسودة ويُعاد التقييم. اكتب ذلك في نافذة القرار.

## 13. الطباعة

`GET SupervisionDocuments/Print/{id}` لكل الأنواع كما في المرحلة 3، وتفاصيل النوع من صفحته. في المحضر: الإقرارات وجدول `bids` وأعضاء اللجنة. في قراري اللجنتين تأتي بيانات المشروع كلها `null`، فأخفِ جدولها من الورقة.

## 14. ما تغيّر في الصفحات السابقة

**حقول صارت تقبل `null`:**

- **الوثيقة، والطباعة، و«بانتظار توقيعي»:** `projectId` و`projectCode` و`projectName` فارغة لقراري لجنتي الفض (60 و61). اعرض مكانها «كل عمليات الفرع».
- **الكفالة:** `contractId` و`contractTitle` و`contractStatus` فارغة لتأمين عرض، وتأتي بدلها `bidId`، `bidStatus`، `tenderId`، `tenderNumber`، `tenderTitle`، `tenderStatus`. الرابط عندها إلى العملية.

**حقول زادت:**

- **الوثيقة:** `tender` (رقم العملية وموضوعها ومسارها وحالتها والمرحلة، لـ62 و63 و64) و`validUntil`. وفلترا القائمة `tenderId` و`validNow`.
- **الكفالة:** فلترا القائمة `tenderId` و`bidId`. و`releaseNeedsReason` تشمل تأمين عرض ما زال ينافس.
- **المشروع:** `tendersCount`، `openTendersCount`، `canAddTender`. أضف تبويب «التعاقد» في صفحته. العملية المفتوحة تمنع إكمال المشروع وإلغاءه، والرسالة تقول ذلك.
- **إعدادات الإشراف:** كائن `contracting`، شكله واحد في العرض والحفظ: `minAnnouncementDays`، `offerValidityDays`، `docsPassScore`، `technicalPassScore`، `technicalWeightPercent`، `objectionDays` (0 = بلا مهلة)، `committeeValidityMonths`. الحفظ بلا هذا الكائن يترك قيمه كما هي، فالنموذج القديم يبقى يعمل. حدود النجاح والوزن والشروط تُنسخ عند إنشاء العملية فلا يغيّرها تعديل الإعدادات بعده. ومدة الإعلان ومهلة الاعتراض ومدة اللجان تُقرأ وقت الخطوة نفسها.
- **القوائم الثابتة** (`SupervisionLookups/Enums`): `tenderPath`، `tenderStatus`، `tenderPhase`، `bidStatus`، `complaintDecision`. وزاد في أدوار اللجنة `3` و`4`.

## 15. الإشعارات والتحديث اللحظي

| `type` | متى | `relatedEntityType` | الوجهة |
|---|---|---|---|
| `SupervisionTenderStep` | حلّت خطوتك: طلب ينتظر اعتماداً أو إعلاناً، بدأ الاستلام، حان الفتح أو التقييم أو المالي، محضر ينتظر كتاب الاعتماد، أُرسيت وتنتظر عقداً، تظلم جديد، تأمينات تنتظر الإفراج. ولمتابع المشروع: ما حُسم منها | `SupervisionTender` | صفحة العملية |
| `SupervisionTenderAlert` | مهلة: لا لجنة فض سارية والتقديم ينتهي بعد يومين، انتهى التقديم ولم تُفتح العروض، انتهت مهلة الاعتراض، انتهت مهلة الفائز | `SupervisionTender` | صفحة العملية |

طلبات التوقيع ونتائجها بالنوعين نفسيهما من المرحلة 3، على `SupervisionDocument`.

**التحديث اللحظي** بالموضوع `supervision`: `SupervisionTender:{id}` لصفحة العملية (وتصلها تغييرات عروضها ومحاضرها)، و`SupervisionBid:{id}` لصفحة العرض، و`SupervisionDocument:{id}` للمحضر والكتاب.

عملان في اللحظة نفسها على عرضين من عملية واحدة يُقبلان معاً. وإن عدّل زميل السجل الذي أمام المستخدم نفسه ردّ 400 برسالة عربية: اعرضها وأعد التحميل.

## 16. صفحة الأدوار

20 صلاحية جديدة في قسم «الإشراف الهندسي». عند أول تشغيل تُعطى لـ SuperAdmin وحده.

| المجموعة | الصلاحيات |
|---|---|
| عمليات التعاقد | `ViewSupervisionTenders`، `CreateSupervisionTender`، `EditSupervisionTender`، `DeleteSupervisionTender`، `ApproveSupervisionTender`، `AnnounceSupervisionTender`، `CloseSupervisionTender` |
| السعر السري | `ViewSupervisionTenderSecretValue`، `SetSupervisionTenderSecretValue` |
| العروض | `ReceiveSupervisionBid`، `EvaluateSupervisionBid`، `EnterSupervisionBidPrices` |
| محاضر الفض | `CreateSupervisionTenderSession`، `EditSupervisionTenderSession`، `DeleteSupervisionTenderSession` |
| كتب الاعتماد | `CreateSupervisionTenderAward`، `EditSupervisionTenderAward`، `DeleteSupervisionTenderAward` |
| التظلمات | `RecordSupervisionComplaint`، `DecideSupervisionComplaint` |

- من يعمل في التعاقد يحتاج `ViewSupervisionTenders` مع صلاحية عمله، و`ViewNotifications` لتصله الخطوات.
- قرارا اللجنتين والإخطار بصلاحيات «وثائق الإشراف» الموجودة، والتأمين الأولي بصلاحيات الكفالات.
- نصوص بعض الصلاحيات السابقة تغيّرت، وتأتي من الخادم.

## 17. ما ليس في هذه المرحلة

- دفتر الشروط الكامل ونص الإعلان الجاهز للطباعة: لم يصل نموذج العقد بعد. ترفق ملفاتهما في مرفقات العملية.
- لا دخول للمقاولين إلى النظام: كل ما يخصهم يُدخله موظفو الفرع.
- لوحة مؤشرات التعاقد وتقاريره في مركز التقارير.
