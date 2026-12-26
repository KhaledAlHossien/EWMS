using System.Text.Json.Serialization;

namespace Application.DTOs.Response.EngineeringSupervision
{
    /// <summary>مقاول في قائمة الاختيار: بلا رقم وطني ولا هاتف. غير المؤهل يظهر بسببه ولا يُختار</summary>
    public class SupervisionContractorBriefDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? CompanyName { get; set; }
        public int Kind { get; set; }
        public string KindName { get; set; } = string.Empty;
        public int Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public string? StatusReason { get; set; }
        public DateTime? StatusUntil { get; set; }
        public bool IsEligible { get; set; }
        /// <summary>تنبيهات لا تمنع: وثائق منتهية</summary>
        public List<string> Warnings { get; set; } = [];
        [JsonIgnore] public DateTime? RegisterExpiry { get; set; }
        [JsonIgnore] public DateTime? UnionExpiry { get; set; }
    }
}
