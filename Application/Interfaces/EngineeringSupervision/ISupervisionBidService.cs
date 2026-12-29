using Application.DTOs.Response.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;

namespace Application.Interfaces.EngineeringSupervision
{
    /// <summary>عروض المقاولين في عمليات التعاقد</summary>
    public interface ISupervisionBidService
    {
        /// <summary>متتبَّع بمقاوله وعلاماته وبطاقته وتأميناته، ومع عمليته ومشروعها ومعاييرها (بلا الأسعار: LoadPricesAsync)</summary>
        Task<SupervisionBid?> GetByIdAsync(int id);
        /// <summary>أسعار بنود العرض المتتبَّع، وبنود عمليته مع بند جدول الكميات</summary>
        Task LoadPricesAsync(SupervisionBid bid);
        /// <summary>عروض العملية بترتيب استلامها</summary>
        Task<List<SupervisionBidDto>> GetForTenderAsync(int tenderId);
        /// <summary>كل معايير العملية وعلامة العرض في كل منها</summary>
        Task<List<SupervisionBidScoreDto>> GetScoresAsync(int bidId, int tenderId);
        /// <summary>كل البنود المطروحة وسعر العرض لكل منها</summary>
        Task<List<SupervisionBidPriceDto>> GetPricesAsync(int bidId, int tenderId);

        Task<int> NextSequenceAsync(int tenderId);
        Task<bool> HasContentAsync(int id);
        Task AddAsync(SupervisionBid bid);
        /// <summary>العرض متتبَّع ومعه عمليته (رمز تزامنها يتغير معه)</summary>
        Task UpdateAsync(SupervisionBid bid, byte[]? expectedRowVersion = null);
        Task DeleteAsync(SupervisionBid bid);
    }
}
