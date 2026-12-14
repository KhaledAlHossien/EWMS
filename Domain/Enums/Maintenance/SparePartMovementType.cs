namespace Domain.Enums.Maintenance
{
    public enum SparePartMovementType
    {
        Receive = 1,  // إدخال: استلام قطع بسعرها ومصدرها
        Issue = 2,    // صرف على طلب صيانة
        Return = 3,   // إرجاع من طلب صيانة (إزالة القطعة من الطلب)
        Adjust = 4    // تسوية: جرد أو تالف
    }
}
