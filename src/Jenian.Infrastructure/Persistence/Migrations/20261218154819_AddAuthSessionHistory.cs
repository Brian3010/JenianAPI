using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Jenian.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthSessionHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM [RefreshTokens];");

            migrationBuilder.CreateTable(
                name: "AuthSession",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SessionDeadlineUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RevokedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RevocationReason = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthSession", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthSession_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokenHistoryEntry",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Token = table.Column<string>(type: "varchar(88)", unicode: false, maxLength: 88, nullable: false, collation: "Latin1_General_100_BIN2"),
                    IssuedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ConsumedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReplacementRefreshToken = table.Column<string>(type: "varchar(88)", unicode: false, maxLength: 88, nullable: true, collation: "Latin1_General_100_BIN2"),
                    OriginalAccessToken = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OriginalAccessTokenExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    OriginalSessionDeadlineUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokenHistoryEntry", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshTokenHistoryEntry_AuthSession_SessionId",
                        column: x => x.SessionId,
                        principalTable: "AuthSession",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuthSession_RevokedAtUtc",
                table: "AuthSession",
                column: "RevokedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_AuthSession_SessionDeadlineUtc",
                table: "AuthSession",
                column: "SessionDeadlineUtc");

            migrationBuilder.CreateIndex(
                name: "IX_AuthSession_UserId",
                table: "AuthSession",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokenHistoryEntry_SessionId",
                table: "RefreshTokenHistoryEntry",
                column: "SessionId",
                unique: true,
                filter: "[ConsumedAtUtc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokenHistoryEntry_Token",
                table: "RefreshTokenHistoryEntry",
                column: "Token",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RefreshTokenHistoryEntry");

            migrationBuilder.DropTable(
                name: "AuthSession");
        }
    }
}
