using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApiForHikka.EfPersistence.Migrations
{
    /// <inheritdoc />
    public partial class FixAnimeRatingReviewId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Reviews_AnimeRatings_AnimeRatingId",
                table: "Reviews");

            migrationBuilder.DropIndex(
                name: "IX_Reviews_AnimeRatingId",
                table: "Reviews");

            migrationBuilder.DropColumn(
                name: "AnimeRatingId",
                table: "Reviews");

            migrationBuilder.DropColumn(
                name: "RewiewId",
                table: "AnimeRatings");

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewId",
                table: "AnimeRatings",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AnimeRatings_ReviewId",
                table: "AnimeRatings",
                column: "ReviewId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AnimeRatings_Reviews_ReviewId",
                table: "AnimeRatings",
                column: "ReviewId",
                principalTable: "Reviews",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AnimeRatings_Reviews_ReviewId",
                table: "AnimeRatings");

            migrationBuilder.DropIndex(
                name: "IX_AnimeRatings_ReviewId",
                table: "AnimeRatings");

            migrationBuilder.DropColumn(
                name: "ReviewId",
                table: "AnimeRatings");

            migrationBuilder.AddColumn<Guid>(
                name: "AnimeRatingId",
                table: "Reviews",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "RewiewId",
                table: "AnimeRatings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_AnimeRatingId",
                table: "Reviews",
                column: "AnimeRatingId");

            migrationBuilder.AddForeignKey(
                name: "FK_Reviews_AnimeRatings_AnimeRatingId",
                table: "Reviews",
                column: "AnimeRatingId",
                principalTable: "AnimeRatings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
