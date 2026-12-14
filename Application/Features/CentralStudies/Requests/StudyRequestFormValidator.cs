using Application.Common;
using Application.DTOs.Request.CentralStudies;
using Domain.Enums.CentralStudiesBranch;
using FluentValidation;

namespace Application.Features.CentralStudies.Requests
{

    public class StudyRequestFormValidator : AbstractValidator<StudyRequestFormDto>
    {
        /// <summary>
        /// رقم المتابع نص حر يقبل أي رمز، حدّه الطول فقط (كان رقم هاتف سورياً، ثم أحرفاً وأرقاماً 2026-11-28؛
        /// قرار المستخدم 2026-11-29: يقبل الرموز). فارغ = لا رقم.
        /// </summary>
        public const int MaxFollowerNumber = 50;

        public StudyRequestFormValidator()
        {
            // الطلب الشفهي بلا رقم: يضع الخادم XXX ويتجاهل ما أُرسل (StudyRequestSupport.Normalize)
            RuleFor(x => x.RequestNumber).OfficialRequestNumber().When(x => !x.IsVerbal);
            RuleFor(x => x.RequestDate).NotEmpty().WithMessage("تاريخ الطلب مطلوب");
            RuleFor(x => x.Urgency).Must(v => Enum.IsDefined(typeof(StudyUrgency), v)).WithMessage("حدد الاستعجال");
            RuleFor(x => x.WorkType).Must(v => Enum.IsDefined(typeof(StudyWorkType), v)).WithMessage("حدد نوع العمل");
            RuleFor(x => x.MainBeneficiaryId).Must(id => id is > 0).WithMessage("اختر الجهة المستفيدة الرئيسية من القائمة");
            RuleFor(x => x.SubBeneficiaryId).GreaterThan(0).When(x => x.SubBeneficiaryId != null).WithMessage("الجهة الفرعية غير صالحة");
            RuleFor(x => x.SubBeneficiary).MaximumLength(200).WithMessage("اسم الجهة الفرعية لا يتجاوز 200 حرف");
            RuleFor(x => x.GovernorateCode).Must(Governorates.IsValidCode).WithMessage("اختر المحافظة من القائمة");
            RuleFor(x => x.DiwanRequestNumber).MaximumLength(50).WithMessage("رقم الديوان لا يتجاوز 50 حرفاً");
            RuleFor(x => x.MinistryArchiveNumber).MaximumLength(50).WithMessage("رقم أرشيف الوزارة لا يتجاوز 50 حرفاً");
            RuleFor(x => x.AdminArchiveNumber).MaximumLength(50).WithMessage("رقم أرشيف الإدارة لا يتجاوز 50 حرفاً");
            RuleFor(x => x.BeneficiaryArchiveNumber).MaximumLength(50).WithMessage("رقم أرشيف الجهة لا يتجاوز 50 حرفاً");
            RuleFor(x => x.EntityCode).MaximumLength(30).WithMessage("رمز الجهة لا يتجاوز 30 حرفاً");
            RuleFor(x => x.Area).MaximumLength(100).WithMessage("المنطقة لا تتجاوز 100 حرف");
            RuleFor(x => x.CityOrVillage).MaximumLength(100).WithMessage("المدينة أو القرية لا تتجاوز 100 حرف");
            RuleFor(x => x.PropertyNature).MaximumLength(100).WithMessage("طبيعة العقار لا تتجاوز 100 حرف");
            RuleFor(x => x.FollowerName).MaximumLength(150).WithMessage("اسم المتابع لا يتجاوز 150 حرفاً");
            RuleFor(x => x.FollowerPhone).MaximumLength(MaxFollowerNumber).WithMessage($"رقم المتابع لا يتجاوز {MaxFollowerNumber} حرفاً");
            RuleFor(x => x.Notes).MaximumLength(2000).WithMessage("الملاحظات لا تتجاوز 2000 حرف");
            RuleFor(x => x.SiteId).GreaterThan(0).When(x => x.SiteId != null).WithMessage("الموقع غير صالح");
            RuleFor(x => x.StudyBranchId).GreaterThan(0).WithMessage("اختر فرع الدراسة (المركزية أو الفرع الجغرافي)");
        }
    }
}
