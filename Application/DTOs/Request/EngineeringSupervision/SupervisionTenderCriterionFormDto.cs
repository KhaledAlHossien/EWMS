namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionTenderCriterionFormDto
    {
        /// <summary>1 الوثائق، 2 الفني (للمسار 3)</summary>
        public int Phase { get; set; }
        public string Title { get; set; } = string.Empty;
        public decimal MaxScore { get; set; }
        /// <summary>شرط لازم: صفر فيه يستبعد العرض</summary>
        public bool IsMandatory { get; set; }
    }
}
