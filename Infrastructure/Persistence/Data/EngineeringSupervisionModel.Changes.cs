using Domain.Entities.EngineeringSupervision;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Data
{
    /// <summary>أوامر التغيير وبنودها وإنذارات المقاولين — تفاصيل بمفتاح وثيقتها (وملحق العقد برأس وثيقته وحده)</summary>
    internal static partial class EngineeringSupervisionModel
    {
        private static void Changes(ModelBuilder builder)
        {
            builder.Entity<SupervisionContractChange>(e =>
            {
                e.HasKey(x => x.DocumentId);
                e.Property(x => x.DocumentId).ValueGeneratedNever();
                e.Property(x => x.RequestedBy).HasConversion<int>();
                e.Property(x => x.Reason).HasMaxLength(2000).IsRequired();
                e.Property(x => x.ValueChange).HasPrecision(18, 2);
                e.Property(x => x.ExceptionalDecision).HasMaxLength(200);
                e.Property(x => x.ExceptionalReason).HasMaxLength(2000);
                e.Property(x => x.ValueBefore).HasPrecision(18, 2);
                e.Property(x => x.IncreasesAfter).HasPrecision(18, 2);
                e.Property(x => x.DecreasesAfter).HasPrecision(18, 2);
                e.HasOne(x => x.Document).WithOne(d => d.Change).HasForeignKey<SupervisionContractChange>(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
                e.ToTable(t =>
                {
                    // التمديد والأيام المبررة لا يجتمعان: كلاهما ينقص أيام الغرامة
                    t.HasCheckConstraint("CK_SupervisionContractChanges_Days", "[JustifiedDays] >= 0 AND ([ExtensionDays] = 0 OR [JustifiedDays] = 0)");
                    t.HasCheckConstraint("CK_SupervisionContractChanges_Exception",
                        "([ExceptionalDecision] IS NULL AND [ExceptionalReason] IS NULL) OR ([ExceptionalDecision] IS NOT NULL AND [ExceptionalReason] IS NOT NULL)");
                });
            });

            builder.Entity<SupervisionContractChangeLine>(e =>
            {
                e.Property(x => x.Code).HasMaxLength(50);
                e.Property(x => x.Description).HasMaxLength(2000);
                e.Property(x => x.Unit).HasMaxLength(30);
                e.Property(x => x.QuantityChange).HasPrecision(18, 3);
                e.Property(x => x.QuantityBefore).HasPrecision(18, 3);
                e.Property(x => x.UnitPrice).HasPrecision(18, 2);
                e.Property(x => x.PriceReason).HasMaxLength(1000);
                e.HasOne(x => x.Change).WithMany(c => c.Lines).HasForeignKey(x => x.ChangeId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.ContractItem).WithMany().HasForeignKey(x => x.ContractItemId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.BoqItem).WithMany().HasForeignKey(x => x.BoqItemId).OnDelete(DeleteBehavior.Restrict);
                // البند مرة واحدة في الأمر
                e.HasIndex(x => new { x.ChangeId, x.ContractItemId }).IsUnique().HasFilter("[ContractItemId] IS NOT NULL");
                e.ToTable(t =>
                {
                    // بند من العقد (نصه هناك)، أو بند جديد بنصه وتعليل سعره
                    t.HasCheckConstraint("CK_SupervisionContractChangeLines_Item",
                        "([Description] IS NULL AND [Unit] IS NULL AND [BoqItemId] IS NULL AND [ContractItemId] IS NOT NULL) " +
                        "OR ([Description] IS NOT NULL AND [Unit] IS NOT NULL AND [PriceReason] IS NOT NULL AND [QuantityChange] > 0)");
                    t.HasCheckConstraint("CK_SupervisionContractChangeLines_Values", "[QuantityChange] <> 0 AND [QuantityBefore] >= 0 AND [UnitPrice] >= 0");
                });
            });

            builder.Entity<SupervisionWarning>(e =>
            {
                e.HasKey(x => x.DocumentId);
                e.Property(x => x.DocumentId).ValueGeneratedNever();
                e.Property(x => x.Reason).HasConversion<int>();
                e.Property(x => x.RequiredAction).HasMaxLength(1000).IsRequired();
                e.Property(x => x.Deadline).HasColumnType("date");
                e.HasOne(x => x.Document).WithOne(d => d.Warning).HasForeignKey<SupervisionWarning>(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
