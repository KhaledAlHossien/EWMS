using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Study_Sub_Beneficiaries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SubBeneficiaryId",
                table: "StudyRequests",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StudySubBeneficiaries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MainBeneficiaryId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudySubBeneficiaries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudySubBeneficiaries_StudyBeneficiaries_MainBeneficiaryId",
                        column: x => x.MainBeneficiaryId,
                        principalTable: "StudyBeneficiaries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudyRequests_SubBeneficiaryId",
                table: "StudyRequests",
                column: "SubBeneficiaryId");

            migrationBuilder.CreateIndex(
                name: "IX_StudySubBeneficiaries_MainBeneficiaryId_Name",
                table: "StudySubBeneficiaries",
                columns: new[] { "MainBeneficiaryId", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_StudyRequests_StudySubBeneficiaries_SubBeneficiaryId",
                table: "StudyRequests",
                column: "SubBeneficiaryId",
                principalTable: "StudySubBeneficiaries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // الجهات الفرعية المكتوبة نصاً في الطلبات تصبح جهات فرعية تحت جهتها الرئيسية، وتُربط الطلبات بها.
            // الاسم المحفوظ في الطلب يبقى كما هو. طلب قديم بلا جهة رئيسية يبقى نصه بلا ربط.
            migrationBuilder.Sql(@"
INSERT INTO StudySubBeneficiaries (MainBeneficiaryId, Name, IsActive)
SELECT r.MainBeneficiaryId, MIN(LTRIM(RTRIM(r.SubBeneficiary))), 1
FROM StudyRequests r
WHERE r.MainBeneficiaryId IS NOT NULL AND r.SubBeneficiary IS NOT NULL AND LTRIM(RTRIM(r.SubBeneficiary)) <> N''
GROUP BY r.MainBeneficiaryId, LTRIM(RTRIM(r.SubBeneficiary));

UPDATE r SET SubBeneficiaryId = s.Id
FROM StudyRequests r
JOIN StudySubBeneficiaries s ON s.MainBeneficiaryId = r.MainBeneficiaryId AND s.Name = LTRIM(RTRIM(r.SubBeneficiary))
WHERE r.SubBeneficiary IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StudyRequests_StudySubBeneficiaries_SubBeneficiaryId",
                table: "StudyRequests");

            migrationBuilder.DropTable(
                name: "StudySubBeneficiaries");

            migrationBuilder.DropIndex(
                name: "IX_StudyRequests_SubBeneficiaryId",
                table: "StudyRequests");

            migrationBuilder.DropColumn(
                name: "SubBeneficiaryId",
                table: "StudyRequests");
        }
    }
}
