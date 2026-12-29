using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Engineering_Supervision_Stage5 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionSettings_Contracting",
                table: "SupervisionSettings");

            migrationBuilder.AddColumn<int>(
                name: "ClosingCause",
                table: "SupervisionTenders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StatusSince",
                table: "SupervisionTenders",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "StepTargetDays",
                table: "SupervisionSettings",
                type: "int",
                nullable: false,
                defaultValue: 7);

            migrationBuilder.AddColumn<DateTime>(
                name: "StatusSince",
                table: "SupervisionContracts",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            // السجلات القائمة: آخر تعديل أقرب ما يُعرف لتاريخ حالتها، وما أُغلق قبل تسجيل السبب «أخرى». ‏EXEC ليصح في سكربت واحد
            foreach (var table in new[] { "SupervisionTenders", "SupervisionContracts" })
                migrationBuilder.Sql($"EXEC(N'UPDATE [{table}] SET [StatusSince] = COALESCE([UpdatedAt], [CreatedAt])')");
            migrationBuilder.Sql("EXEC(N'UPDATE [SupervisionTenders] SET [ClosingCause] = 6 WHERE [Status] IN (10, 11)')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionSettings_Contracting",
                table: "SupervisionSettings",
                sql: "[MinAnnouncementDays] >= 0 AND [OfferValidityDays] >= 0 AND [ObjectionDays] >= 0 AND [CommitteeValidityMonths] > 0 AND [StepTargetDays] > 0 AND [DocsPassScore] >= 0 AND [TechnicalPassScore] >= 0 AND [TechnicalWeightPercent] BETWEEN 0 AND 100");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SupervisionSettings_Contracting",
                table: "SupervisionSettings");

            migrationBuilder.DropColumn(
                name: "ClosingCause",
                table: "SupervisionTenders");

            migrationBuilder.DropColumn(
                name: "StatusSince",
                table: "SupervisionTenders");

            migrationBuilder.DropColumn(
                name: "StepTargetDays",
                table: "SupervisionSettings");

            migrationBuilder.DropColumn(
                name: "StatusSince",
                table: "SupervisionContracts");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SupervisionSettings_Contracting",
                table: "SupervisionSettings",
                sql: "[MinAnnouncementDays] >= 0 AND [OfferValidityDays] >= 0 AND [ObjectionDays] >= 0 AND [CommitteeValidityMonths] > 0 AND [DocsPassScore] >= 0 AND [TechnicalPassScore] >= 0 AND [TechnicalWeightPercent] BETWEEN 0 AND 100");
        }
    }
}
