namespace Application.DTOs.Request.EngineeringSupervision
{
    public class SupervisionTenderItemFormDto
    {
        public int BoqItemId { get; set; }
        /// <summary>المطروح منه: كله أو جزء</summary>
        public decimal Quantity { get; set; }
    }
}
