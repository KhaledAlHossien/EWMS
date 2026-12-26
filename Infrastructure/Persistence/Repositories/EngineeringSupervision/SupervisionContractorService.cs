using Application.DTOs.Request.EngineeringSupervision;
using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Domain.Enums.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionContractorService : SupervisionRepositoryBase, ISupervisionContractorService
    {
        public SupervisionContractorService(DataContext context) : base(context) { }

        public Task<SupervisionContractor?> GetByIdAsync(int id) =>
            _context.SupervisionContractors.FirstOrDefaultAsync(c => c.Id == id);

        private IQueryable<SupervisionContractorDto> Rows(IQueryable<SupervisionContractor> query) =>
            query.AsNoTracking().Select(c => new SupervisionContractorDto
            {
                Id = c.Id,
                Kind = (int)c.Kind,
                Name = c.Name,
                CompanyName = c.CompanyName,
                NationalId = c.NationalId,
                Phone = c.Phone,
                Address = c.Address,
                Specialty = c.Specialty,
                CommercialRegister = c.CommercialRegister,
                CommercialRegisterExpiry = c.CommercialRegisterExpiry,
                UnionMembership = c.UnionMembership,
                UnionMembershipExpiry = c.UnionMembershipExpiry,
                FinancialCapacityUsd = c.FinancialCapacityUsd,
                Status = (int)c.Status,
                StatusReason = c.StatusReason,
                StatusDecisionNumber = c.StatusDecisionNumber,
                StatusDecisionDate = c.StatusDecisionDate,
                StatusUntil = c.StatusUntil,
                Notes = c.Notes,
                ContractsCount = _context.SupervisionContracts.Count(x => x.ContractorId == c.Id),
                OpenContractsCount = _context.SupervisionContracts.Count(x => x.ContractorId == c.Id
                    && x.Status != SupervisionContractStatus.FinallyAccepted
                    && x.Status != SupervisionContractStatus.Terminated
                    && x.Status != SupervisionContractStatus.Cancelled),
                CreatedByName = c.CreatedBy.FullName,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                RowVersion = c.RowVersion
            });

        public Task<SupervisionContractorDto?> GetDtoAsync(int id) =>
            Rows(_context.SupervisionContractors.Where(c => c.Id == id)).FirstOrDefaultAsync();

        private static IQueryable<SupervisionContractor> Matching(IQueryable<SupervisionContractor> query, string? search)
        {
            if (string.IsNullOrWhiteSpace(search)) return query;
            var text = search.Trim();
            return query.Where(c => c.Name.Contains(text)
                || (c.CompanyName != null && c.CompanyName.Contains(text))
                || (c.NationalId != null && c.NationalId.Contains(text))
                || (c.CommercialRegister != null && c.CommercialRegister.Contains(text))
                || (c.Phone != null && c.Phone.Contains(text)));
        }

        public async Task<(List<SupervisionContractorDto> Items, int Total)> SearchAsync(SupervisionContractorFilterDto filter, int page, int pageSize)
        {
            var query = Matching(_context.SupervisionContractors, filter.Search);
            if (filter.Kind is int kind) query = query.Where(c => (int)c.Kind == kind);
            if (filter.Status is int status) query = query.Where(c => (int)c.Status == status);

            var total = await query.CountAsync();
            var ids = await query.OrderBy(c => c.Name).ThenBy(c => c.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(c => c.Id).ToListAsync();
            if (ids.Count == 0) return ([], total);
            var rows = await Rows(_context.SupervisionContractors.Where(c => ids.Contains(c.Id))).ToListAsync();
            return (rows.OrderBy(r => ids.IndexOf(r.Id)).ToList(), total);
        }

        public async Task<List<SupervisionContractorBriefDto>> GetBriefAsync(string? search, int limit) =>
            await Matching(_context.SupervisionContractors.AsNoTracking(), search)
                .OrderBy(c => c.Name).ThenBy(c => c.Id).Take(limit)
                .Select(c => new SupervisionContractorBriefDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    CompanyName = c.CompanyName,
                    Kind = (int)c.Kind,
                    Status = (int)c.Status,
                    StatusReason = c.StatusReason,
                    StatusUntil = c.StatusUntil,
                    RegisterExpiry = c.CommercialRegisterExpiry,
                    UnionExpiry = c.UnionMembershipExpiry
                })
                .ToListAsync();

        public async Task<(string? ByNationalId, string? ByRegister)> FindDuplicatesAsync(string? nationalId, string? commercialRegister, int? excludeId = null)
        {
            var others = _context.SupervisionContractors.Where(c => c.Id != excludeId);
            var byNationalId = nationalId == null ? null
                : await others.Where(c => c.NationalId == nationalId).Select(c => c.Name).FirstOrDefaultAsync();
            var byRegister = commercialRegister == null ? null
                : await others.Where(c => c.CommercialRegister == commercialRegister).Select(c => c.Name).FirstOrDefaultAsync();
            return (byNationalId, byRegister);
        }

        public Task<bool> HasContractsAsync(int id) => _context.SupervisionContracts.AnyAsync(c => c.ContractorId == id);

        public async Task AddAsync(SupervisionContractor contractor)
        {
            _context.SupervisionContractors.Add(contractor);
            await SaveChangesAsync();
        }

        public async Task UpdateAsync(SupervisionContractor contractor, byte[]? expectedRowVersion = null)
        {
            ExpectVersion(contractor, expectedRowVersion);
            await SaveChangesAsync();
        }

        public async Task DeleteAsync(SupervisionContractor contractor)
        {
            _context.SupervisionContractors.Remove(contractor);
            await SaveChangesAsync();
        }
    }
}
