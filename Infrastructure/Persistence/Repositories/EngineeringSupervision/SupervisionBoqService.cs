using Application.DTOs.Response.EngineeringSupervision;
using Application.Interfaces.EngineeringSupervision;
using Domain.Entities.EngineeringSupervision;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.EngineeringSupervision
{
    public class SupervisionBoqService : SupervisionRepositoryBase, ISupervisionBoqService
    {
        public SupervisionBoqService(DataContext context) : base(context) { }

        public Task<SupervisionBoq?> GetByIdAsync(int id) =>
            _context.SupervisionBoqs.Include(b => b.Project).FirstOrDefaultAsync(b => b.Id == id);

        private IQueryable<SupervisionBoqDto> Rows(IQueryable<SupervisionBoq> query) =>
            query.AsNoTracking().Select(b => new SupervisionBoqDto
            {
                Id = b.Id,
                ProjectId = b.ProjectId,
                VersionNumber = b.VersionNumber,
                IsCurrent = b.IsCurrent,
                Currency = (int)b.Currency,
                SourceFileName = b.SourceFileName,
                ItemsCount = b.Items.Count,
                // بلا أي سعر تقديري: null لا صفر
                EstimatedTotal = b.Items.Any(i => i.EstimatedUnitPrice != null)
                    ? b.Items.Where(i => i.EstimatedUnitPrice != null).Sum(i => Math.Round(i.Quantity * i.EstimatedUnitPrice!.Value, 2))
                    : null,
                ImportedByName = b.ImportedBy.FullName,
                ImportedAt = b.ImportedAt,
                InUse = _context.SupervisionContractItems.Any(i => i.BoqItem!.BoqId == b.Id) || _context.SupervisionTenderItems.Any(i => i.BoqItem.BoqId == b.Id)
                    || _context.SupervisionContractChangeLines.Any(l => l.BoqItem!.BoqId == b.Id)
            });

        public async Task<List<SupervisionBoqDto>> GetForProjectAsync(int projectId) =>
            (await Rows(_context.SupervisionBoqs.Where(b => b.ProjectId == projectId)).ToListAsync())
            .OrderByDescending(b => b.VersionNumber).ToList();

        public async Task<SupervisionBoqDto?> GetDtoAsync(int id)
        {
            var dto = await Rows(_context.SupervisionBoqs.Where(b => b.Id == id)).FirstOrDefaultAsync();
            if (dto == null) return null;
            dto.Items = (await _context.SupervisionBoqItems.AsNoTracking().Where(i => i.BoqId == id)
                    .Select(i => new SupervisionBoqItemDto
                    {
                        Id = i.Id,
                        SortOrder = i.SortOrder,
                        Code = i.Code,
                        Section = i.Section,
                        Description = i.Description,
                        Unit = i.Unit,
                        Quantity = i.Quantity,
                        EstimatedUnitPrice = i.EstimatedUnitPrice
                    })
                    .ToListAsync())
                .OrderBy(i => i.SortOrder).ThenBy(i => i.Id).ToList();
            return dto;
        }

        public async Task AddVersionAsync(SupervisionBoq boq)
        {
            // حفظان في معاملة: النسخة السابقة تُنزع عنها «المعمول بها» أولاً (الفهرس الفريد يسمح بواحدة)
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var last = await _context.SupervisionBoqs.Where(b => b.ProjectId == boq.ProjectId).MaxAsync(b => (int?)b.VersionNumber) ?? 0;
            var current = await _context.SupervisionBoqs.FirstOrDefaultAsync(b => b.ProjectId == boq.ProjectId && b.IsCurrent);
            if (current != null)
            {
                current.IsCurrent = false;
                await SaveChangesAsync();
            }
            boq.VersionNumber = last + 1;
            boq.IsCurrent = true;
            _context.SupervisionBoqs.Add(boq);
            await SaveChangesAsync();
            await transaction.CommitAsync();
        }

        public async Task<bool> InUseAsync(int id) =>
            await _context.SupervisionContractItems.AnyAsync(i => i.BoqItem!.BoqId == id) || await _context.SupervisionTenderItems.AnyAsync(i => i.BoqItem.BoqId == id)
            || await _context.SupervisionContractChangeLines.AnyAsync(l => l.BoqItem!.BoqId == id);

        public async Task DeleteAsync(SupervisionBoq boq)
        {
            var projectId = boq.ProjectId;
            var wasCurrent = boq.IsCurrent;
            await using var transaction = await _context.Database.BeginTransactionAsync();
            _context.SupervisionBoqs.Remove(boq);   // بنودها معها (Cascade)
            await SaveChangesAsync();
            if (wasCurrent)
            {
                var latest = await _context.SupervisionBoqs.Where(b => b.ProjectId == projectId).OrderByDescending(b => b.VersionNumber).FirstOrDefaultAsync();
                if (latest != null)
                {
                    latest.IsCurrent = true;
                    await SaveChangesAsync();
                }
            }
            await transaction.CommitAsync();
        }

        public Task<List<SupervisionBoqItem>> GetItemsAsync(IReadOnlyCollection<int> itemIds) =>
            _context.SupervisionBoqItems.AsNoTracking().Include(i => i.Boq).Where(i => itemIds.Contains(i.Id)).ToListAsync();

        public Task<List<SupervisionBoqItem>> GetCurrentItemsAsync(int projectId) =>
            _context.SupervisionBoqItems.AsNoTracking().Where(i => i.Boq.ProjectId == projectId && i.Boq.IsCurrent).ToListAsync();

        public Task<List<SupervisionBoqItemCode>> GetItemCodesAsync(IReadOnlyCollection<int> boqIds) =>
            _context.SupervisionBoqItems.AsNoTracking().Where(i => boqIds.Contains(i.BoqId))
                .Select(i => new SupervisionBoqItemCode(i.BoqId, i.Id, i.Code)).ToListAsync();
    }
}
