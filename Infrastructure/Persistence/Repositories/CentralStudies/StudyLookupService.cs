using Application.DTOs.Response.CentralStudies;
using Application.Interfaces.CentralStudies;
using Domain.Entities.CentralStudiesBranch;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories.CentralStudies
{
    public class StudyLookupService : StudyRepositoryBase, IStudyLookupService
    {
        public StudyLookupService(DataContext context) : base(context) { }

        // ----- أفرع الدراسات -----
        public async Task<List<StudyBranch>> GetStudyBranchesAsync(int? branchLimit, int? branchId, bool activeOnly) =>
            await _context.StudyBranches.Include(x => x.Branch)
                .Where(x => (branchLimit == null || x.BranchId == branchLimit) && (branchId == null || x.BranchId == branchId)
                            && (!activeOnly || x.IsActive))
                .OrderBy(x => x.Branch.Name).ThenBy(x => x.Code).AsNoTracking().ToListAsync();

        public async Task<StudyBranch?> GetStudyBranchAsync(int id) =>
            await _context.StudyBranches.Include(x => x.Branch).FirstOrDefaultAsync(x => x.Id == id);

        public async Task<bool> StudyBranchCodeExistsAsync(int branchId, int code, int? excludeId = null) =>
            await _context.StudyBranches.AnyAsync(x => x.BranchId == branchId && x.Code == code && x.Id != excludeId);

        public async Task<bool> StudyBranchNameExistsAsync(int branchId, string name, int? excludeId = null) =>
            await _context.StudyBranches.AnyAsync(x => x.BranchId == branchId && x.Name == name && x.Id != excludeId);

        public async Task<HashSet<int>> StudyBranchesInUseAsync(IEnumerable<int> ids)
        {
            var list = ids.Distinct().ToList();
            if (list.Count == 0) return [];
            var used = await _context.StudyRequests.Where(r => list.Contains(r.StudyBranchId))
                .Select(r => r.StudyBranchId).Distinct().ToListAsync();
            return used.ToHashSet();
        }

        // ----- أنواع المرفقات -----
        public async Task<List<StudyAttachmentType>> GetAttachmentTypesAsync(bool activeOnly) =>
            await _context.StudyAttachmentTypes.Where(x => !activeOnly || x.IsActive)
                .OrderBy(x => x.Name).AsNoTracking().ToListAsync();

        public async Task<StudyAttachmentType?> GetAttachmentTypeAsync(int id) =>
            await _context.StudyAttachmentTypes.FirstOrDefaultAsync(x => x.Id == id);

        public async Task<bool> AttachmentTypeNameExistsAsync(string name, int? excludeId = null) =>
            await _context.StudyAttachmentTypes.AnyAsync(x => x.Name == name && x.Id != excludeId);

        public async Task<bool> AttachmentTypeInUseAsync(int id) =>
            await _context.StudyAttachments.AnyAsync(a => a.AttachmentTypeId == id);

        // ----- الاختصاصات -----
        public async Task<List<EngineeringDiscipline>> GetDisciplinesAsync(bool activeOnly) =>
            await _context.EngineeringDisciplines.Where(x => !activeOnly || x.IsActive)
                .OrderBy(x => x.Name).AsNoTracking().ToListAsync();

        public async Task<EngineeringDiscipline?> GetDisciplineAsync(int id) =>
            await _context.EngineeringDisciplines.FirstOrDefaultAsync(x => x.Id == id);

        public async Task<bool> DisciplineNameExistsAsync(string name, int? excludeId = null) =>
            await _context.EngineeringDisciplines.AnyAsync(x => x.Name == name && x.Id != excludeId);

        public async Task<bool> DisciplineInUseAsync(int id) =>
            await _context.ResponseStaffEstimates.AnyAsync(s => s.DisciplineId == id)
            || await _context.StartOrderStaff.AnyAsync(e => e.DisciplineId == id);

        public async Task<int> CountActiveDisciplinesAsync(IEnumerable<int> ids)
        {
            var list = ids.Distinct().ToList();
            return await _context.EngineeringDisciplines.CountAsync(d => list.Contains(d.Id) && d.IsActive);
        }

        // ----- الجهات المستفيدة -----
        public async Task<List<StudyBeneficiary>> GetBeneficiariesAsync(bool activeOnly) =>
            await _context.StudyBeneficiaries.Where(x => !activeOnly || (x.IsActive && x.Code != null && x.Code != ""))
                .OrderBy(x => x.Name).AsNoTracking().ToListAsync();

        public async Task<StudyBeneficiary?> GetBeneficiaryAsync(int id) =>
            await _context.StudyBeneficiaries.FirstOrDefaultAsync(x => x.Id == id);

        public async Task<bool> BeneficiaryNameExistsAsync(string name, int? excludeId = null) =>
            await _context.StudyBeneficiaries.AnyAsync(x => x.Name == name && x.Id != excludeId);

        public async Task<bool> BeneficiaryCodeExistsAsync(string code, int? excludeId = null) =>
            await _context.StudyBeneficiaries.AnyAsync(x => x.Code == code && x.Id != excludeId);

        // الجهات المستفيدة قائمة مشتركة: يختارها طلب الدراسة ومشروع الإشراف
        public async Task<bool> BeneficiaryInUseAsync(int id) =>
            await _context.StudyRequests.AnyAsync(x => x.MainBeneficiaryId == id)
            || await _context.SupervisionProjects.AnyAsync(x => x.OwnerBeneficiaryId == id);

        public async Task<bool> BeneficiaryHasSubsAsync(int id) =>
            await _context.StudySubBeneficiaries.AnyAsync(x => x.MainBeneficiaryId == id);

        // ----- الجهات الفرعية -----
        public async Task<List<StudySubBeneficiary>> GetSubBeneficiariesAsync(int? mainBeneficiaryId, bool activeOnly) =>
            await _context.StudySubBeneficiaries.Include(x => x.MainBeneficiary)
                .Where(x => (mainBeneficiaryId == null || x.MainBeneficiaryId == mainBeneficiaryId)
                            && (!activeOnly || (x.IsActive && x.MainBeneficiary.IsActive)))
                .OrderBy(x => x.MainBeneficiary.Name).ThenBy(x => x.Name).AsNoTracking().ToListAsync();

        public async Task<StudySubBeneficiary?> GetSubBeneficiaryAsync(int id) =>
            await _context.StudySubBeneficiaries.Include(x => x.MainBeneficiary).FirstOrDefaultAsync(x => x.Id == id);

        public async Task<bool> SubBeneficiaryNameExistsAsync(int mainBeneficiaryId, string name, int? excludeId = null) =>
            await _context.StudySubBeneficiaries.AnyAsync(x => x.MainBeneficiaryId == mainBeneficiaryId && x.Name == name && x.Id != excludeId);

        public async Task<HashSet<int>> SubBeneficiariesInUseAsync(IEnumerable<int> ids)
        {
            var list = ids.Distinct().ToList();
            if (list.Count == 0) return [];
            var used = await _context.StudyRequests.Where(r => r.SubBeneficiaryId != null && list.Contains(r.SubBeneficiaryId.Value))
                .Select(r => r.SubBeneficiaryId!.Value).Distinct().ToListAsync();
            used.AddRange(await _context.SupervisionProjects.Where(p => p.SubBeneficiaryId != null && list.Contains(p.SubBeneficiaryId.Value))
                .Select(p => p.SubBeneficiaryId!.Value).Distinct().ToListAsync());
            return used.ToHashSet();
        }

        // ----- موظفو الفرع لقوائم الاختيار (إسقاط مباشر: لا تُقرأ الحقول الحساسة أصلاً) -----
        public async Task<List<StudyEmployeeDto>> GetEmployeesAsync(int branchId, int? departmentId) =>
            await _context.Users.AsNoTracking()
                .Where(u => u.IsActive && u.BranchId == branchId && (departmentId == null || u.DepartmentId == departmentId))
                .OrderBy(u => u.Department == null ? null : u.Department.Name).ThenBy(u => u.FullName).ThenBy(u => u.Id)
                .Select(u => new StudyEmployeeDto
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    DepartmentId = u.DepartmentId,
                    DepartmentName = u.Department == null ? null : u.Department.Name,
                    OfficeId = u.OfficeId,
                    OfficeName = u.Office == null ? null : u.Office.Name
                })
                .ToListAsync();

        // ----- مشترك -----
        public async Task AddAsync<T>(T entity) where T : class
        {
            _context.Add(entity);
            await SaveChangesAsync();
        }

        public async Task RemoveAsync<T>(T entity) where T : class
        {
            _context.Remove(entity);
            await SaveChangesAsync();
        }

        public Task SaveAsync() => SaveChangesAsync();
    }
}
