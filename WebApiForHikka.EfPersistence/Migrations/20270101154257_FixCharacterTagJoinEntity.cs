using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApiForHikka.EfPersistence.Migrations
{
    /// <inheritdoc />
    public partial class FixCharacterTagJoinEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TagAnimes_Characters_CharactersId",
                table: "TagAnimes");

            migrationBuilder.DropIndex(
                name: "IX_TagAnimes_CharactersId",
                table: "TagAnimes");

            migrationBuilder.DropColumn(
                name: "CharactersId",
                table: "TagAnimes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CharactersId",
                table: "TagAnimes",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_TagAnimes_CharactersId",
                table: "TagAnimes",
                column: "CharactersId");

            migrationBuilder.AddForeignKey(
                name: "FK_TagAnimes_Characters_CharactersId",
                table: "TagAnimes",
                column: "CharactersId",
                principalTable: "Characters",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
