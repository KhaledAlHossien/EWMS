using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// توقيع رئيس الفرع على اعتماد ضبط الجودة (قرار المستخدم 2026-12-12، المساران): سطور StudyApprovals بمالك جديد QualityProjectId
    /// (NoAction كمخطط التنفيذ الزمني — مسار حذف متسلسل ثانٍ مرفوض)، وأعمدة توقيع رئيس الفرع ورفضه على المشروع، ووصفا الصلاحيتين.
    /// لا بيانات تتغير: لا مشروع في الخطوة 2 معتمد قبلها (الاعتماد كان ينقله إلى 3)، والمعتمدة سابقاً تبقى بلا سطور.
    /// </summary>
    public partial class Study_Quality_Branch_Head_Signature : Migration
    {
        private const string BranchHeadOld = "التوقيع بصفة رئيس الفرع (التكليفات وإشعارات الرد قبل الديوان وأوامر البدء ومخططات التنفيذ الزمني)، وفي معاملات الديوان: الإحالة إلى مدير المشاريع بموافقة أو رفض، أو الإعادة إلى الديوان";
        private const string BranchHeadNew = "التوقيع بصفة رئيس الفرع (التكليفات وإشعارات الرد قبل الديوان وأوامر البدء واعتماد ضبط الجودة في المشروع ومخططات التنفيذ الزمني)، وفي معاملات الديوان: الإحالة إلى مدير المشاريع بموافقة أو رفض، أو الإعادة إلى الديوان";
        private const string QualityOld = "التوقيع بصفة ضبط الجودة في اعتماد المخططات الأولي، واعتماد خطوة ضبط الجودة في المشروع بتوقيعه أو إعادته إلى الأقسام، وأولاً على مخطط التنفيذ الزمني لمشاريع الأفرع الجغرافية (مشاريع فرعه، لقسم ضبط الجودة)";
        private const string QualityNew = "التوقيع بصفة ضبط الجودة في اعتماد المخططات الأولي، واعتماد خطوة ضبط الجودة في المشروع بتوقيعه (ثم يوقّعها رئيس الفرع) أو إعادته إلى الأقسام، وأولاً على مخطط التنفيذ الزمني لمشاريع الأفرع الجغرافية (مشاريع فرعه، لقسم ضبط الجودة)";
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StudyApprovals_OneOwner",
                table: "StudyApprovals");

            migrationBuilder.AddColumn<DateTime>(
                name: "QualityBranchHeadApprovedAt",
                table: "StudyProjects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "QualityBranchHeadReturnReason",
                table: "StudyProjects",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "QualityBranchHeadReturnedAt",
                table: "StudyProjects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "QualityProjectId",
                table: "StudyApprovals",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudyApprovals_QualityProjectId_SignerRole",
                table: "StudyApprovals",
                columns: new[] { "QualityProjectId", "SignerRole" },
                unique: true,
                filter: "[QualityProjectId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudyApprovals_OneOwner",
                table: "StudyApprovals",
                sql: "(CASE WHEN [AssignmentId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ResponseId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [StartOrderId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DesignApprovalId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ProjectId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DiwanTransactionId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ScheduleProjectId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [QualityProjectId] IS NULL THEN 0 ELSE 1 END) = 1");

            migrationBuilder.AddForeignKey(
                name: "FK_StudyApprovals_StudyProjects_QualityProjectId",
                table: "StudyApprovals",
                column: "QualityProjectId",
                principalTable: "StudyProjects",
                principalColumn: "Id");

            migrationBuilder.Sql($"UPDATE Permissions SET Description = N'{BranchHeadNew}' WHERE Name = N'SignStudyAsBranchHead';");
            migrationBuilder.Sql($"UPDATE Permissions SET Description = N'{QualityNew}' WHERE Name = N'SignStudyAsQualityControl';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // ما ينتظر رئيس الفرع اعتمدته الجودة: يُعدّ معتمداً (الخطوة 3) كما قبل هذه الهجرة، ثم تُحذف سطوره
            migrationBuilder.Sql("UPDATE StudyProjects SET QualityPhase = 3 WHERE QualityPhase = 2 AND QualityApprovedAt IS NOT NULL;");
            migrationBuilder.Sql("DELETE FROM StudyApprovals WHERE QualityProjectId IS NOT NULL;");
            migrationBuilder.Sql($"UPDATE Permissions SET Description = N'{BranchHeadOld}' WHERE Name = N'SignStudyAsBranchHead';");
            migrationBuilder.Sql($"UPDATE Permissions SET Description = N'{QualityOld}' WHERE Name = N'SignStudyAsQualityControl';");

            migrationBuilder.DropForeignKey(
                name: "FK_StudyApprovals_StudyProjects_QualityProjectId",
                table: "StudyApprovals");

            migrationBuilder.DropIndex(
                name: "IX_StudyApprovals_QualityProjectId_SignerRole",
                table: "StudyApprovals");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudyApprovals_OneOwner",
                table: "StudyApprovals");

            migrationBuilder.DropColumn(
                name: "QualityBranchHeadApprovedAt",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "QualityBranchHeadReturnReason",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "QualityBranchHeadReturnedAt",
                table: "StudyProjects");

            migrationBuilder.DropColumn(
                name: "QualityProjectId",
                table: "StudyApprovals");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudyApprovals_OneOwner",
                table: "StudyApprovals",
                sql: "(CASE WHEN [AssignmentId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ResponseId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [StartOrderId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DesignApprovalId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ProjectId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DiwanTransactionId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [ScheduleProjectId] IS NULL THEN 0 ELSE 1 END) = 1");
        }
    }
}
