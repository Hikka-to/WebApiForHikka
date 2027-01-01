using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApiForHikka.EfPersistence.Migrations
{
    /// <inheritdoc />
    public partial class FixSchemaIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Animes_Kinds_KindId",
                table: "Animes");

            migrationBuilder.DropForeignKey(
                name: "FK_Animes_Periods_PeriodId",
                table: "Animes");

            migrationBuilder.DropForeignKey(
                name: "FK_Animes_RestrictedRatings_RestrictedRatingId",
                table: "Animes");

            migrationBuilder.DropForeignKey(
                name: "FK_Animes_Sources_SourceId",
                table: "Animes");

            migrationBuilder.DropForeignKey(
                name: "FK_Animes_Statuses_StatusId",
                table: "Animes");

            migrationBuilder.DropForeignKey(
                name: "FK_AnimeVideos_AnimeVideoKinds_AnimeVideoKindId",
                table: "AnimeVideos");

            migrationBuilder.DropForeignKey(
                name: "FK_CommentReports_CommentReportTypes_CommentReportTypeId",
                table: "CommentReports");

            migrationBuilder.DropForeignKey(
                name: "FK_LanguageMediaplayers_Formats_FormatId",
                table: "LanguageMediaplayers");

            migrationBuilder.DropForeignKey(
                name: "FK_LanguageMediaplayers_Languages_LanguageId",
                table: "LanguageMediaplayers");

            migrationBuilder.DropForeignKey(
                name: "FK_LanguageMediaplayers_Mediaplayers_MediaplayerId",
                table: "LanguageMediaplayers");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Resources_ResourceId",
                table: "Notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_Relateds_RelatedTypes_RelatedTypeId",
                table: "Relateds");

            migrationBuilder.DropForeignKey(
                name: "FK_UserAnimeLists_UserAnimeListTypes_UserAnimeListTypeId",
                table: "UserAnimeLists");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId_AnimeId",
                table: "Notifications");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_AnimeId",
                table: "Notifications",
                columns: new[] { "UserId", "AnimeId" });

            migrationBuilder.CreateIndex(
                name: "IX_Episodes_AnimeId",
                table: "Episodes",
                column: "AnimeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Animes_Kinds_KindId",
                table: "Animes",
                column: "KindId",
                principalTable: "Kinds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Animes_Periods_PeriodId",
                table: "Animes",
                column: "PeriodId",
                principalTable: "Periods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Animes_RestrictedRatings_RestrictedRatingId",
                table: "Animes",
                column: "RestrictedRatingId",
                principalTable: "RestrictedRatings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Animes_Sources_SourceId",
                table: "Animes",
                column: "SourceId",
                principalTable: "Sources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Animes_Statuses_StatusId",
                table: "Animes",
                column: "StatusId",
                principalTable: "Statuses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AnimeVideos_AnimeVideoKinds_AnimeVideoKindId",
                table: "AnimeVideos",
                column: "AnimeVideoKindId",
                principalTable: "AnimeVideoKinds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CommentReports_CommentReportTypes_CommentReportTypeId",
                table: "CommentReports",
                column: "CommentReportTypeId",
                principalTable: "CommentReportTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Episodes_Animes_AnimeId",
                table: "Episodes",
                column: "AnimeId",
                principalTable: "Animes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_LanguageMediaplayers_Formats_FormatId",
                table: "LanguageMediaplayers",
                column: "FormatId",
                principalTable: "Formats",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LanguageMediaplayers_Languages_LanguageId",
                table: "LanguageMediaplayers",
                column: "LanguageId",
                principalTable: "Languages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LanguageMediaplayers_Mediaplayers_MediaplayerId",
                table: "LanguageMediaplayers",
                column: "MediaplayerId",
                principalTable: "Mediaplayers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Resources_ResourceId",
                table: "Notifications",
                column: "ResourceId",
                principalTable: "Resources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Relateds_RelatedTypes_RelatedTypeId",
                table: "Relateds",
                column: "RelatedTypeId",
                principalTable: "RelatedTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_UserAnimeLists_UserAnimeListTypes_UserAnimeListTypeId",
                table: "UserAnimeLists",
                column: "UserAnimeListTypeId",
                principalTable: "UserAnimeListTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Animes_Kinds_KindId",
                table: "Animes");

            migrationBuilder.DropForeignKey(
                name: "FK_Animes_Periods_PeriodId",
                table: "Animes");

            migrationBuilder.DropForeignKey(
                name: "FK_Animes_RestrictedRatings_RestrictedRatingId",
                table: "Animes");

            migrationBuilder.DropForeignKey(
                name: "FK_Animes_Sources_SourceId",
                table: "Animes");

            migrationBuilder.DropForeignKey(
                name: "FK_Animes_Statuses_StatusId",
                table: "Animes");

            migrationBuilder.DropForeignKey(
                name: "FK_AnimeVideos_AnimeVideoKinds_AnimeVideoKindId",
                table: "AnimeVideos");

            migrationBuilder.DropForeignKey(
                name: "FK_CommentReports_CommentReportTypes_CommentReportTypeId",
                table: "CommentReports");

            migrationBuilder.DropForeignKey(
                name: "FK_Episodes_Animes_AnimeId",
                table: "Episodes");

            migrationBuilder.DropForeignKey(
                name: "FK_LanguageMediaplayers_Formats_FormatId",
                table: "LanguageMediaplayers");

            migrationBuilder.DropForeignKey(
                name: "FK_LanguageMediaplayers_Languages_LanguageId",
                table: "LanguageMediaplayers");

            migrationBuilder.DropForeignKey(
                name: "FK_LanguageMediaplayers_Mediaplayers_MediaplayerId",
                table: "LanguageMediaplayers");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Resources_ResourceId",
                table: "Notifications");

            migrationBuilder.DropForeignKey(
                name: "FK_Relateds_RelatedTypes_RelatedTypeId",
                table: "Relateds");

            migrationBuilder.DropForeignKey(
                name: "FK_UserAnimeLists_UserAnimeListTypes_UserAnimeListTypeId",
                table: "UserAnimeLists");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId_AnimeId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Episodes_AnimeId",
                table: "Episodes");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_AnimeId",
                table: "Notifications",
                columns: new[] { "UserId", "AnimeId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Animes_Kinds_KindId",
                table: "Animes",
                column: "KindId",
                principalTable: "Kinds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Animes_Periods_PeriodId",
                table: "Animes",
                column: "PeriodId",
                principalTable: "Periods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Animes_RestrictedRatings_RestrictedRatingId",
                table: "Animes",
                column: "RestrictedRatingId",
                principalTable: "RestrictedRatings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Animes_Sources_SourceId",
                table: "Animes",
                column: "SourceId",
                principalTable: "Sources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Animes_Statuses_StatusId",
                table: "Animes",
                column: "StatusId",
                principalTable: "Statuses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AnimeVideos_AnimeVideoKinds_AnimeVideoKindId",
                table: "AnimeVideos",
                column: "AnimeVideoKindId",
                principalTable: "AnimeVideoKinds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CommentReports_CommentReportTypes_CommentReportTypeId",
                table: "CommentReports",
                column: "CommentReportTypeId",
                principalTable: "CommentReportTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_LanguageMediaplayers_Formats_FormatId",
                table: "LanguageMediaplayers",
                column: "FormatId",
                principalTable: "Formats",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_LanguageMediaplayers_Languages_LanguageId",
                table: "LanguageMediaplayers",
                column: "LanguageId",
                principalTable: "Languages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_LanguageMediaplayers_Mediaplayers_MediaplayerId",
                table: "LanguageMediaplayers",
                column: "MediaplayerId",
                principalTable: "Mediaplayers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Resources_ResourceId",
                table: "Notifications",
                column: "ResourceId",
                principalTable: "Resources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Relateds_RelatedTypes_RelatedTypeId",
                table: "Relateds",
                column: "RelatedTypeId",
                principalTable: "RelatedTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UserAnimeLists_UserAnimeListTypes_UserAnimeListTypeId",
                table: "UserAnimeLists",
                column: "UserAnimeListTypeId",
                principalTable: "UserAnimeListTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
