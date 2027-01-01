using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebApiForHikka.Constants.Models.Users;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.Domain.Models.Relation;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.SharedFunction.Extensions;

namespace WebApiForHikka.EfPersistence.Data;

public class HikkaDbContext(DbContextOptions<HikkaDbContext> options)
    : IdentityDbContext<User, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<SeoAddition> SeoAdditions { get; set; }
    public DbSet<Period> Periods { get; set; }
    public DbSet<Status> Statuses { get; set; }
    public DbSet<Kind> Kinds { get; set; }
    public DbSet<Source> Sources { get; set; }
    public DbSet<Format> Formats { get; set; }
    public DbSet<Tag> Tags { get; set; }
    public DbSet<RestrictedRating> RestrictedRatings { get; set; }
    public DbSet<Country> Countries { get; set; }
    public DbSet<Studio> Studios { get; set; }
    public DbSet<Dub> Dubs { get; set; }
    public DbSet<Mediaplayer> Mediaplayers { get; set; }
    public DbSet<TagAnime> TagAnimes { get; set; }
    public DbSet<CountryAnime> CountryAnimes { get; set; }
    public DbSet<DubAnime> DubAnimes { get; set; }
    public DbSet<Anime> Animes { get; set; }
    public DbSet<AnimeBackdrop> AnimeBackdrops { get; set; }
    public DbSet<AnimeVideoKind> AnimeVideoKinds { get; set; }
    public DbSet<AnimeVideo> AnimeVideos { get; set; }
    public DbSet<AlternativeName> AlternativeNames { get; set; }
    public DbSet<ExternalLink> ExternalLinks { get; set; }
    public DbSet<RelatedType> RelatedTypes { get; set; }
    public DbSet<AnimeGroup> AnimeGroups { get; set; }
    public DbSet<Related> Relateds { get; set; }
    public DbSet<Season> Seasons { get; set; }
    public DbSet<Similar> Similars { get; set; }
    public DbSet<Episode> Episodes { get; set; }
    public DbSet<EpisodeImage> EpisodeImages { get; set; }
    public DbSet<Collection> Collections { get; set; }
    public DbSet<CollectionAnime> CollectionAnimes { get; set; }
    public DbSet<Language> Languages { get; set; }
    public DbSet<Comment> Comments { get; set; }
    public DbSet<LanguageMediaplayer> LanguageMediaplayers { get; set; }
    public DbSet<Provider> Providers { get; set; }
    public DbSet<UserSetting> UserSettings { get; set; }
    public DbSet<UserAnimeListType> UserAnimeListTypes { get; set; }
    public DbSet<EmojiGroup> EmojiGroups { get; set; }
    public DbSet<UserAnimeList> UserAnimeLists { get; set; }
    public DbSet<AnimeRating> AnimeRatings { get; set; }
    public DbSet<CommentReportType> CommentReportTypes { get; set; }
    public DbSet<CommentReport> CommentReports { get; set; }
    public DbSet<CommentLike> CommentLikes { get; set; }
    public DbSet<Resource> Resources { get; set; }

    public DbSet<Review> Reviews { get; set; }
    public DbSet<ReviewLike> ReviewLikes { get; set; }
    public DbSet<UserRecommendation> UserRecomendations { get; set; }
    public DbSet<UserWatchHistory> UserWatchHistories { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<SearchHistory> SearchHistories { get; set; }
    public DbSet<Character> Characters { get; set; }
    public DbSet<TagCharacter> TagCharacters { get; set; }
    public DbSet<AnimeCharacter> AnimeCharacters { get; set; }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Enums
        var modelsAssembly = typeof(IModel).Assembly;
        var enumTypes = modelsAssembly.GetTypes().Where(t =>
            (t.Namespace?.Contains("Enums") ?? false) && t.IsEnum);
        var hasPostgresEnum = typeof(NpgsqlModelBuilderExtensions).GetMethods().First(m =>
            m is
            {
                Name: nameof(NpgsqlModelBuilderExtensions.HasPostgresEnum),
                IsGenericMethod: true
            } && m.GetParameters().Length == 4);
        foreach (var enumType in enumTypes)
            hasPostgresEnum.MakeGenericMethod(enumType).Invoke(null, [modelBuilder, null, null, null]);

        // Relations
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(e => e.ClrType.GenericIsSubclassOf(typeof(RelationModel<,>))))
        {
            var relationType = entityType.ClrType.GetSubclassType(typeof(RelationModel<,>))!;
            var firstType = relationType.GetGenericArguments()[0];
            var secondType = relationType.GetGenericArguments()[1];

            var firstName = firstType.Name;
            var secondName = firstType == secondType ? $"Second{secondType.Name}" : secondType.Name;

            var firstIdName = $"{firstName}Id";
            var secondIdName = $"{secondName}Id";

            modelBuilder.Entity(entityType.ClrType).Property("FirstId").HasColumnName(firstIdName);
            modelBuilder.Entity(entityType.ClrType).Property("SecondId").HasColumnName(secondIdName);
        }

        // Comments
        modelBuilder.Entity<Commentable>().UseTptMappingStrategy();

        // Configure the self-referencing relationship
        modelBuilder.Entity<Tag>()
            .HasOne(t => t.ParentTag)
            .WithMany(t => t.Tags)
            .HasForeignKey("ParentId");

        modelBuilder.Entity<IdentityRole<Guid>>().HasData(
            new IdentityRole<Guid>
            {
                Id = Guid.Parse("2ae998d7-d8b1-4616-a0b3-60d29eca6c90"),
                Name = UserStringConstants.AdminRole,
                NormalizedName = UserStringConstants.AdminRole.ToUpperInvariant(),
                ConcurrencyStamp = null
            },
            new IdentityRole<Guid>
            {
                Id = Guid.Parse("b1e76313-b130-44f8-ae76-6aff097064aa"),
                Name = UserStringConstants.UserRole,
                NormalizedName = UserStringConstants.UserRole.ToUpperInvariant(),
                ConcurrencyStamp = null
            },
            new IdentityRole<Guid>
            {
                Id = Guid.Parse("5bf717f2-e546-417f-b33a-40eab3eafc96"),
                Name = UserStringConstants.BannedRole,
                NormalizedName = UserStringConstants.BannedRole.ToUpperInvariant(),
                ConcurrencyStamp = null
            }
        );

        //User
        modelBuilder.Entity<User>()
            .HasMany(e => e.Roles)
            .WithMany()
            .UsingEntity<IdentityUserRole<Guid>>();

        //Anime
        modelBuilder.Entity<Anime>()
            .HasMany(e => e.Tags)
            .WithMany(e => e.Animes)
            .UsingEntity<TagAnime>();

        modelBuilder.Entity<Anime>()
            .HasMany(e => e.Countries)
            .WithMany(e => e.Animes)
            .UsingEntity<CountryAnime>();

        modelBuilder.Entity<Anime>()
            .HasMany(e => e.Dubs)
            .WithMany(e => e.Animes)
            .UsingEntity<DubAnime>();

        modelBuilder.Entity<Anime>()
            .HasMany(e => e.RelatedAnimeGroups)
            .WithMany(e => e.RelatedAnimes)
            .UsingEntity<Related>();

        modelBuilder.Entity<Anime>()
            .HasMany(e => e.SeasonAnimeGroups)
            .WithMany(e => e.SeasonAnimes)
            .UsingEntity<Season>();

        modelBuilder.Entity<Anime>()
            .HasMany(e => e.SimilarChildAnimes)
            .WithMany(e => e.SimilarParentAnimes)
            .UsingEntity<Similar>(
                r => r.HasOne(e => e.First).WithMany(),
                l => l.HasOne(e => e.Second).WithMany());

        modelBuilder.Entity<Anime>()
            .HasMany(e => e.Collections)
            .WithMany(e => e.Animes)
            .UsingEntity<CollectionAnime>();

        //Character
        modelBuilder.Entity<Character>()
                    .HasMany(e => e.Tags)
                    .WithMany(e => e.Characters)
                    .UsingEntity<TagCharacter>();

        modelBuilder.Entity<Character>()
                    .HasMany(e => e.Animes)
                    .WithMany(e => e.Characters)
                    .UsingEntity<AnimeCharacter>();

        // Episode
        modelBuilder.Entity<Episode>()
            .HasOne<Anime>()
            .WithMany()
            .HasForeignKey(e => e.AnimeId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Episode>()
            .HasIndex(e => e.AnimeId);

        // Notification
        modelBuilder.Entity<Notification>()
            .HasIndex(n => new { n.FirstId, n.SecondId })
            .IsUnique(false);

        // Domain indexes
        modelBuilder.Entity<CommentLike>()
            .HasIndex("CommentId", "UserId")
            .IsUnique();

        modelBuilder.Entity<ReviewLike>()
            .HasIndex("ReviewId", "UserId")
            .IsUnique();

        modelBuilder.Entity<SeoAddition>()
            .HasIndex(s => s.Slug);

        // Prevent destructive cascading deletes from lookup/reference tables
        HashSet<Type> lookupEntityTypes =
        [
            typeof(Kind),
            typeof(Status),
            typeof(Period),
            typeof(Source),
            typeof(RestrictedRating),
            typeof(Format),
            typeof(Language),
            typeof(Mediaplayer),
            typeof(RelatedType),
            typeof(CommentReportType),
            typeof(UserAnimeListType),
            typeof(AnimeVideoKind),
            typeof(Provider),
            typeof(Resource)
        ];

        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes()
                     .SelectMany(e => e.GetForeignKeys())
                     .Where(fk => lookupEntityTypes.Contains(fk.PrincipalEntityType.ClrType)))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}