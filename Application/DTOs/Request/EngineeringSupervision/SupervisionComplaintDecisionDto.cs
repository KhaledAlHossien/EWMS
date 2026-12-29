namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionComplaintDecisionDto
    {
        /// <summary>2 مقبول، 3 مرفوض، 1 تراجع عن القرار</summary>
        public int Decision { get; set; }
        /// <summary>نص القرار (أو سبب التراجع عنه)</summary>
        public string? Note { get; set; }
        /// <summary>تاريخ القرار؛ يلزم مع 2 و3</summary>
        public DateTime? DecidedAt { get; set; }
        public byte[]? RowVersion { get; set; }
    }
}
