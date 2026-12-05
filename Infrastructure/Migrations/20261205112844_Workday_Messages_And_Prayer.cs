using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Workday_Messages_And_Prayer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Category",
                table: "WelcomeMessages",
                type: "int",
                nullable: false,
                defaultValue: 1);   // الرسائل الموجودة: Greeting

            migrationBuilder.AddColumn<int>(
                name: "DaysOfWeek",
                table: "WelcomeMessages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystem",
                table: "WelcomeMessages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Period",
                table: "WelcomeMessages",
                type: "int",
                nullable: false,
                defaultValue: 1);   // الرسائل الموجودة: Login

            migrationBuilder.AddColumn<int>(
                name: "Season",
                table: "WelcomeMessages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "WelcomeMessages",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "WorkdaySettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    WorkStart = table.Column<TimeOnly>(type: "time", nullable: false),
                    WorkEnd = table.Column<TimeOnly>(type: "time", nullable: false),
                    WorkDays = table.Column<int>(type: "int", nullable: false),
                    RamadanEnabled = table.Column<bool>(type: "bit", nullable: false),
                    RamadanStart = table.Column<DateOnly>(type: "date", nullable: true),
                    RamadanEnd = table.Column<DateOnly>(type: "date", nullable: true),
                    RamadanWorkStart = table.Column<TimeOnly>(type: "time", nullable: true),
                    RamadanWorkEnd = table.Column<TimeOnly>(type: "time", nullable: true),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Latitude = table.Column<double>(type: "float", nullable: false),
                    Longitude = table.Column<double>(type: "float", nullable: false),
                    UtcOffsetMinutes = table.Column<int>(type: "int", nullable: false),
                    CalcMethod = table.Column<int>(type: "int", nullable: false),
                    AsrMethod = table.Column<int>(type: "int", nullable: false),
                    FajrAdjust = table.Column<int>(type: "int", nullable: false),
                    SunriseAdjust = table.Column<int>(type: "int", nullable: false),
                    DhuhrAdjust = table.Column<int>(type: "int", nullable: false),
                    AsrAdjust = table.Column<int>(type: "int", nullable: false),
                    MaghribAdjust = table.Column<int>(type: "int", nullable: false),
                    IshaAdjust = table.Column<int>(type: "int", nullable: false),
                    FajrIqamaMinutes = table.Column<int>(type: "int", nullable: false),
                    DhuhrIqamaMinutes = table.Column<int>(type: "int", nullable: false),
                    AsrIqamaMinutes = table.Column<int>(type: "int", nullable: false),
                    MaghribIqamaMinutes = table.Column<int>(type: "int", nullable: false),
                    IshaIqamaMinutes = table.Column<int>(type: "int", nullable: false),
                    PrayerReminderMinutes = table.Column<int>(type: "int", nullable: false),
                    PrayerRemindersEnabled = table.Column<bool>(type: "bit", nullable: false),
                    HealthRemindersEnabled = table.Column<bool>(type: "bit", nullable: false),
                    HealthReminderEveryMinutes = table.Column<int>(type: "int", nullable: false),
                    EndOfDaySummaryEnabled = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedByUserId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkdaySettings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WelcomeMessages_IsActive_Period",
                table: "WelcomeMessages",
                columns: new[] { "IsActive", "Period" });

            // الصف الافتراضي لإعدادات الدوام (Id = 1): دمشق، 8:00–15:30 من الأحد إلى الخميس، رابطة العالم الإسلامي (2)،
            // دوام رمضان 9:00–14:00، الإقامة: الفجر 20، الظهر 15، العصر 10، المغرب 5، العشاء 10 — نفس WorkdaySettings.Defaults()
            migrationBuilder.Sql(@"
INSERT INTO [WorkdaySettings] ([Id], [WorkStart], [WorkEnd], [WorkDays], [RamadanEnabled], [RamadanStart], [RamadanEnd],
    [RamadanWorkStart], [RamadanWorkEnd], [City], [Latitude], [Longitude], [UtcOffsetMinutes], [CalcMethod], [AsrMethod],
    [FajrAdjust], [SunriseAdjust], [DhuhrAdjust], [AsrAdjust], [MaghribAdjust], [IshaAdjust],
    [FajrIqamaMinutes], [DhuhrIqamaMinutes], [AsrIqamaMinutes], [MaghribIqamaMinutes], [IshaIqamaMinutes],
    [PrayerReminderMinutes], [PrayerRemindersEnabled], [HealthRemindersEnabled], [HealthReminderEveryMinutes], [EndOfDaySummaryEnabled],
    [UpdatedAt], [UpdatedByUserId])
VALUES (1, '08:00', '15:30', 31, 1, NULL, NULL,
    '09:00', '14:00', N'دمشق', 33.5138, 36.2765, 180, 2, 1,
    0, 0, 0, 0, 0, 0,
    20, 15, 10, 5, 10,
    15, 1, 1, 120, 1,
    NULL, NULL);");

            // مكتبة رسائل الدوام الأولية (65 رسالة من الواجهة، 2026-12-05-seed-workday-messages.json): مفعّلة ومن مكتبة النظام
            migrationBuilder.Sql(@"
INSERT INTO [WelcomeMessages] ([Title], [Message], [IsActive], [Period], [Category], [DaysOfWeek], [Source], [Season], [IsSystem], [CreatedAt])
VALUES
(N'أهلاً بك يا {الاسم}', N'سعداء بعودتك، نتمنى لك يوماً موفقاً ومثمراً.', 1, 1, 1, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'مرحباً {الاسم}', N'كل يوم فرصة جديدة لإنجاز أفضل، بالتوفيق.', 1, 1, 1, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'رمضان كريم يا {الاسم}', N'تقبّل الله صيامك وقيامك، ونسأل الله لك يوماً مباركاً.', 1, 1, 1, 0, NULL, 1, 1, SYSUTCDATETIME()),
(N'بكّرت اليوم يا {الاسم}', N'بداية مبكرة تعني يوماً أهدأ وإنجازاً أكبر، بارك الله في وقتك.', 1, 2, 1, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'بركة البكور', N'«اللهم بارِك لأمتي في بُكورِها»', 1, 2, 3, 0, N'رواه أبو داود والترمذي', 0, 1, SYSUTCDATETIME()),
(N'صباح الخير يا {الاسم}', N'صباح مليء بالنشاط والتوفيق، لنبدأ يومنا بهمّة.', 1, 3, 1, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'صباح النور', N'نسأل الله أن يكون يومك هذا أوله صلاحاً وأوسطه فلاحاً وآخره نجاحاً.', 1, 3, 1, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'بداية أسبوع جديد', N'أسبوع جديد وصفحة جديدة يا {الاسم}، ضع أهم ثلاث مهام لهذا الأسبوع وابدأ بأولها.', 1, 3, 1, 1, NULL, 0, 1, SYSUTCDATETIME()),
(N'أذكار الصباح', N'أصبحنا وأصبح الملك لله، والحمد لله، لا إله إلا الله وحده لا شريك له، له الملك وله الحمد وهو على كل شيء قدير.', 1, 3, 2, 0, N'رواه مسلم', 0, 1, SYSUTCDATETIME()),
(N'أذكار الصباح', N'اللهم بك أصبحنا، وبك أمسينا، وبك نحيا، وبك نموت، وإليك النشور.', 1, 3, 2, 0, N'رواه الترمذي', 0, 1, SYSUTCDATETIME()),
(N'سيد الاستغفار', N'اللهم أنت ربي لا إله إلا أنت، خلقتني وأنا عبدك، وأنا على عهدك ووعدك ما استطعت، أعوذ بك من شر ما صنعت، أبوء لك بنعمتك عليّ، وأبوء بذنبي فاغفر لي، فإنه لا يغفر الذنوب إلا أنت.', 1, 3, 2, 0, N'رواه البخاري', 0, 1, SYSUTCDATETIME()),
(N'أذكار الصباح', N'بسم الله الذي لا يضر مع اسمه شيء في الأرض ولا في السماء وهو السميع العليم (ثلاث مرات).', 1, 3, 2, 0, N'رواه أبو داود والترمذي', 0, 1, SYSUTCDATETIME()),
(N'أذكار الصباح', N'رضيت بالله رباً، وبالإسلام ديناً، وبمحمد ﷺ نبياً (ثلاث مرات).', 1, 3, 2, 0, N'رواه أبو داود', 0, 1, SYSUTCDATETIME()),
(N'دعاء الصباح', N'اللهم إني أسألك علماً نافعاً، ورزقاً طيباً، وعملاً متقبلاً.', 1, 3, 2, 0, N'رواه ابن ماجه', 0, 1, SYSUTCDATETIME()),
(N'أذكار الصباح', N'اللهم عافني في بدني، اللهم عافني في سمعي، اللهم عافني في بصري، لا إله إلا أنت (ثلاث مرات).', 1, 3, 2, 0, N'رواه أبو داود', 0, 1, SYSUTCDATETIME()),
(N'أذكار الصباح', N'يا حيّ يا قيوم برحمتك أستغيث، أصلح لي شأني كله، ولا تكلني إلى نفسي طرفة عين.', 1, 3, 2, 0, N'رواه النسائي في الكبرى والحاكم', 0, 1, SYSUTCDATETIME()),
(N'أذكار الصباح', N'حسبي الله لا إله إلا هو، عليه توكلت وهو رب العرش العظيم (سبع مرات).', 1, 3, 2, 0, N'رواه أبو داود', 0, 1, SYSUTCDATETIME()),
(N'تسبيح', N'سبحان الله وبحمده (مئة مرة)، حُطّت خطاياه وإن كانت مثل زبد البحر.', 1, 3, 2, 0, N'متفق عليه', 0, 1, SYSUTCDATETIME()),
(N'ابدأ بالأهم', N'خصّص أول ساعة لأصعب مهمة لديك، فالذهن في الصباح في أفضل حالاته.', 1, 3, 4, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'خطة اليوم', N'دقيقتان لكتابة ما ستنجزه اليوم توفّر عليك ساعات من التشتت. جرّب «مفكرتي».', 1, 3, 4, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'إتقان العمل', N'«إن الله يحب إذا عمل أحدكم عملاً أن يتقنه»', 1, 4, 3, 0, N'رواه الطبراني والبيهقي', 0, 1, SYSUTCDATETIME()),
(N'قليل دائم', N'«أحبّ الأعمال إلى الله أدومها وإن قلّ»', 1, 4, 3, 0, N'متفق عليه', 0, 1, SYSUTCDATETIME()),
(N'آية', N'﴿وَقُلِ اعْمَلُوا فَسَيَرَى اللَّهُ عَمَلَكُمْ وَرَسُولُهُ وَالْمُؤْمِنُونَ﴾', 1, 4, 3, 0, N'التوبة: 105', 0, 1, SYSUTCDATETIME()),
(N'آية', N'﴿إِنَّا لَا نُضِيعُ أَجْرَ مَنْ أَحْسَنَ عَمَلًا﴾', 1, 4, 3, 0, N'الكهف: 30', 0, 1, SYSUTCDATETIME()),
(N'الابتسامة', N'«تبسّمك في وجه أخيك لك صدقة»', 1, 4, 3, 0, N'رواه الترمذي', 0, 1, SYSUTCDATETIME()),
(N'تركيز', N'أغلق الإشعارات غير الضرورية لمدة 25 دقيقة وركّز على مهمة واحدة، ثم خذ 5 دقائق راحة.', 1, 4, 4, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'قسّم المهمة', N'المهمة الكبيرة تصبح سهلة حين تقسّمها إلى خطوات صغيرة واضحة. استخدم قائمة التحقق في المهمة.', 1, 4, 4, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'رد سريع', N'إن كان الأمر يستغرق أقل من دقيقتين فأنجزه الآن ولا تؤجله.', 1, 4, 4, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'خطوة بخطوة', N'لا تنتظر الظروف المثالية، ابدأ بما بين يديك وستتضح الطريق.', 1, 4, 5, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'أثرك مهم', N'عملك اليوم يصنع فرقاً لزملائك وللمراجعين، شكراً لجهدك يا {الاسم}.', 1, 4, 5, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'اشرب الماء', N'كوب ماء الآن يحسّن تركيزك ونشاطك، لا تنتظر العطش.', 1, 4, 6, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'خفّف الجهد', N'أنت صائم: وزّع المهام الثقيلة على أول الدوام، وخذ فترات راحة قصيرة.', 1, 4, 6, 0, NULL, 1, 1, SYSUTCDATETIME()),
(N'استراحة للعين', N'قاعدة 20-20-20: كل 20 دقيقة انظر إلى شيء على بعد 6 أمتار لمدة 20 ثانية.', 1, 5, 6, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'تحرّك قليلاً', N'قم من مكانك دقيقتين، تمدّد وحرّك كتفيك ورقبتك، فالجلوس الطويل يرهق الجسم.', 1, 5, 6, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'جلستك', N'اجعل الشاشة بمستوى عينيك وظهرك مستنداً، جلسة صحيحة = يوم أقل تعباً.', 1, 5, 6, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'اشرب الماء', N'مضى نصف الدوام، هل شربت ما يكفي من الماء اليوم؟', 1, 5, 6, 0, NULL, 2, 1, SYSUTCDATETIME()),
(N'مراجعة منتصف اليوم', N'ما الذي أنجزته حتى الآن؟ وما الأهم فيما تبقّى؟ أعد ترتيب أولوياتك.', 1, 5, 4, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'تواصل واضح', N'رسالة واضحة من سطرين خير من اجتماع طويل. حدّد المطلوب والموعد.', 1, 5, 4, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'آية', N'﴿فَإِنَّ مَعَ الْعُسْرِ يُسْرًا﴾', 1, 5, 3, 0, N'الشرح: 5', 0, 1, SYSUTCDATETIME()),
(N'آية', N'﴿وَأَن لَّيْسَ لِلْإِنسَانِ إِلَّا مَا سَعَىٰ﴾', 1, 5, 3, 0, N'النجم: 39', 0, 1, SYSUTCDATETIME()),
(N'الشكر', N'«من لا يشكر الناس لا يشكر الله»، كلمة شكر لزميل ساعدك تصنع يومه.', 1, 5, 3, 0, N'رواه أبو داود والترمذي', 0, 1, SYSUTCDATETIME()),
(N'استمر', N'النجاح مجموع جهود صغيرة تتكرر كل يوم، أنت على الطريق الصحيح.', 1, 5, 5, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'فرحة الصائم', N'«للصائم فرحتان: فرحة عند فطره، وفرحة عند لقاء ربه»', 1, 5, 3, 0, N'متفق عليه', 1, 1, SYSUTCDATETIME()),
(N'رمضان', N'«من صام رمضان إيماناً واحتساباً غُفر له ما تقدّم من ذنبه»', 1, 5, 3, 0, N'متفق عليه', 1, 1, SYSUTCDATETIME()),
(N'قبيل نهاية الدوام', N'بقي نصف ساعة، أنهِ ما بدأته وحدّث حالة مهامك على لوحة المهام.', 1, 6, 4, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'جهّز للغد', N'اكتب أول مهمة ستبدأ بها غداً، فتبدأ صباحك دون تردد.', 1, 6, 4, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'لا تترك معلّقاً', N'هل هناك رد أو موافقة ينتظرها أحد منك؟ أنجزها قبل المغادرة.', 1, 6, 4, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'ختام الأسبوع', N'آخر يوم في الأسبوع: راجع ما أنجزته، وأغلق المهام المنتهية، ودوّن ما ينتقل إلى الأسبوع القادم.', 1, 6, 4, 16, NULL, 0, 1, SYSUTCDATETIME()),
(N'كفارة المجلس', N'سبحانك اللهم وبحمدك، أشهد أن لا إله إلا أنت، أستغفرك وأتوب إليك.', 1, 6, 2, 0, N'رواه أبو داود والترمذي', 0, 1, SYSUTCDATETIME()),
(N'يعطيك العافية يا {الاسم}', N'شكراً على جهدك اليوم، نتمنى لك مساءً هادئاً وراحة مستحقة.', 1, 7, 7, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'انتهى الدوام', N'أنجزت ما عليك، اترك العمل في المكتب واستمتع بوقتك مع أهلك.', 1, 7, 7, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'عطلة سعيدة', N'انتهى أسبوع العمل، شكراً لعطائك يا {الاسم}، نراك بخير بعد العطلة.', 1, 7, 7, 16, NULL, 0, 1, SYSUTCDATETIME()),
(N'إفطاراً شهياً', N'انتهى الدوام، تقبّل الله صيامك، وإفطاراً هنيئاً مع أهلك.', 1, 7, 7, 0, NULL, 1, 1, SYSUTCDATETIME()),
(N'أذكار المساء', N'أمسينا وأمسى الملك لله، والحمد لله، لا إله إلا الله وحده لا شريك له، له الملك وله الحمد وهو على كل شيء قدير.', 1, 7, 2, 0, N'رواه مسلم', 0, 1, SYSUTCDATETIME()),
(N'أذكار المساء', N'اللهم بك أمسينا، وبك أصبحنا، وبك نحيا، وبك نموت، وإليك المصير.', 1, 7, 2, 0, N'رواه الترمذي', 0, 1, SYSUTCDATETIME()),
(N'أذكار المساء', N'أعوذ بكلمات الله التامات من شر ما خلق (ثلاث مرات).', 1, 7, 2, 0, N'رواه مسلم', 0, 1, SYSUTCDATETIME()),
(N'أذكار المساء', N'بسم الله الذي لا يضر مع اسمه شيء في الأرض ولا في السماء وهو السميع العليم (ثلاث مرات).', 1, 7, 2, 0, N'رواه أبو داود والترمذي', 0, 1, SYSUTCDATETIME()),
(N'دعاء الإفطار', N'ذهب الظمأ، وابتلّت العروق، وثبت الأجر إن شاء الله.', 1, 7, 2, 0, N'رواه أبو داود', 1, 1, SYSUTCDATETIME()),
(N'ما زلت هنا يا {الاسم}؟', N'انتهى الدوام منذ قليل، شكراً لتفانيك، ولا تنسَ أن الراحة جزء من الإنجاز.', 1, 8, 7, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'خذ قسطاً من الراحة', N'العمل الطويل يقلل التركيز، أنهِ ما بين يديك وأكمل غداً بذهن صافٍ.', 1, 8, 6, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'جمعة مباركة يا {الاسم}', N'تقبّل الله منا ومنكم، يوم الجمعة يوم راحة وعبادة.', 1, 9, 1, 32, NULL, 0, 1, SYSUTCDATETIME()),
(N'يوم الجمعة', N'«إنّ من أفضل أيامكم يوم الجمعة... فأكثِروا عليّ من الصلاة فيه»', 1, 9, 3, 32, N'رواه أبو داود', 0, 1, SYSUTCDATETIME()),
(N'سورة الكهف', N'«من قرأ سورة الكهف يوم الجمعة أضاء له من النور ما بين الجمعتين»', 1, 9, 3, 32, N'رواه الحاكم والبيهقي', 0, 1, SYSUTCDATETIME()),
(N'عطلة سعيدة يا {الاسم}', N'اليوم عطلة رسمية، نتمنى لك وقتاً طيباً مع عائلتك.', 1, 10, 1, 0, NULL, 0, 1, SYSUTCDATETIME()),
(N'الراحة حق', N'العطلة فرصة لتجديد طاقتك، لا بأس أن تؤجّل العمل إلى يوم الدوام.', 1, 10, 6, 0, NULL, 0, 1, SYSUTCDATETIME());");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // رسائل المكتبة المزروعة تُحذف مع أعمدتها؛ ما أضافه المسؤول يبقى
            migrationBuilder.Sql("DELETE FROM [WelcomeMessages] WHERE [IsSystem] = 1;");

            migrationBuilder.DropTable(
                name: "WorkdaySettings");

            migrationBuilder.DropIndex(
                name: "IX_WelcomeMessages_IsActive_Period",
                table: "WelcomeMessages");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "WelcomeMessages");

            migrationBuilder.DropColumn(
                name: "DaysOfWeek",
                table: "WelcomeMessages");

            migrationBuilder.DropColumn(
                name: "IsSystem",
                table: "WelcomeMessages");

            migrationBuilder.DropColumn(
                name: "Period",
                table: "WelcomeMessages");

            migrationBuilder.DropColumn(
                name: "Season",
                table: "WelcomeMessages");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "WelcomeMessages");
        }
    }
}
