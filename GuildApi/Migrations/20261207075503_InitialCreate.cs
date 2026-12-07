using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GuildApi.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Guild",
                columns: table => new
                {
                    GuildId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    GuildName = table.Column<string>(type: "varchar(50)", nullable: false, collation: "utf8mb4_0900_as_ci"),
                    MaxMembers = table.Column<int>(type: "int", nullable: false),
                    Treasury = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Guild", x => x.GuildId);
                    table.CheckConstraint("CK_Guild_MaxMembers", "`MaxMembers` BETWEEN 10 AND 50");
                    table.CheckConstraint("CK_Guild_Treasury", "`Treasury` >= 0");
                })
                .Annotation("Relational:Collation", "utf8mb4_0900_ai_ci");

            migrationBuilder.CreateTable(
                name: "Player",
                columns: table => new
                {
                    PlayerId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    Username = table.Column<string>(type: "varchar(20)", nullable: false, collation: "utf8mb4_0900_ai_ci"),
                    DisplayName = table.Column<string>(type: "varchar(50)", nullable: false, collation: "utf8mb4_0900_ai_ci"),
                    PasswordHash = table.Column<string>(type: "varchar(255)", nullable: false, collation: "utf8mb4_0900_ai_ci"),
                    Gold = table.Column<int>(type: "int", nullable: false),
                    Role = table.Column<string>(type: "varchar(10)", nullable: false, collation: "utf8mb4_0900_ai_ci"),
                    IsLocked = table.Column<bool>(type: "bit(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Player", x => x.PlayerId);
                    table.CheckConstraint("CK_Player_Gold", "`Gold` >= 0");
                    table.CheckConstraint("CK_Player_Role", "`Role` IN ('Player', 'Admin')");
                })
                .Annotation("Relational:Collation", "utf8mb4_0900_ai_ci");

            migrationBuilder.CreateTable(
                name: "GuildMember",
                columns: table => new
                {
                    PlayerId = table.Column<int>(type: "int", nullable: false),
                    GuildId = table.Column<int>(type: "int", nullable: false),
                    Rank = table.Column<string>(type: "varchar(10)", nullable: false, collation: "utf8mb4_0900_ai_ci"),
                    ContributedGold = table.Column<int>(type: "int", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuildMember", x => x.PlayerId);
                    table.CheckConstraint("CK_GuildMember_ContributedGold", "`ContributedGold` >= 0");
                    table.CheckConstraint("CK_GuildMember_Rank", "`Rank` IN ('Leader', 'Officer', 'Member')");
                    table.ForeignKey(
                        name: "FK_GuildMember_Guild_GuildId",
                        column: x => x.GuildId,
                        principalTable: "Guild",
                        principalColumn: "GuildId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GuildMember_Player_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "Player",
                        principalColumn: "PlayerId",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("Relational:Collation", "utf8mb4_0900_ai_ci");

            migrationBuilder.CreateTable(
                name: "JoinRequest",
                columns: table => new
                {
                    RequestId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    PlayerId = table.Column<int>(type: "int", nullable: false),
                    GuildId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "varchar(10)", nullable: false, collation: "utf8mb4_0900_ai_ci"),
                    CreatedAt = table.Column<DateTime>(type: "datetime", nullable: false),
                    HandledAt = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JoinRequest", x => x.RequestId);
                    table.CheckConstraint("CK_JoinRequest_Status", "`Status` IN ('Pending', 'Accepted', 'Rejected', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_JoinRequest_Guild_GuildId",
                        column: x => x.GuildId,
                        principalTable: "Guild",
                        principalColumn: "GuildId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_JoinRequest_Player_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "Player",
                        principalColumn: "PlayerId",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("Relational:Collation", "utf8mb4_0900_ai_ci");

            migrationBuilder.CreateIndex(
                name: "IX_Guild_GuildName",
                table: "Guild",
                column: "GuildName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuildMember_GuildId",
                table: "GuildMember",
                column: "GuildId");

            migrationBuilder.CreateIndex(
                name: "IX_JoinRequest_GuildId",
                table: "JoinRequest",
                column: "GuildId");

            migrationBuilder.CreateIndex(
                name: "IX_JoinRequest_PlayerId",
                table: "JoinRequest",
                column: "PlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_Player_Username",
                table: "Player",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GuildMember");

            migrationBuilder.DropTable(
                name: "JoinRequest");

            migrationBuilder.DropTable(
                name: "Guild");

            migrationBuilder.DropTable(
                name: "Player");
        }
    }
}
