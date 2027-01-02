using FluentAssertions;
using WebApiForHikka.Domain;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.Domain.Models.WithoutSeoAddition;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.EfPersistence.Repositories;
using WebApiForHikka.EfPersistence.Repositories.WithSeoAddition;
using WebApiForHikka.SharedFunction.Filtering;
using WebApiForHikka.Test.Shared;

namespace WebApiForHikka.Test.Repository;

public class FilteringSecurityAndValidationTest : SharedTest
{
    private static readonly string[] SensitiveIdentityFields =
    [
        nameof(User.PasswordHash),
        nameof(User.SecurityStamp),
        nameof(User.ConcurrencyStamp),
        nameof(User.NormalizedEmail),
        nameof(User.NormalizedUserName),
        nameof(User.PhoneNumber),
        nameof(User.PhoneNumberConfirmed),
        nameof(User.TwoFactorEnabled),
        nameof(User.LockoutEnd),
        nameof(User.LockoutEnabled),
        nameof(User.AccessFailedCount),
        nameof(User.Email),
        nameof(User.EmailConfirmed),
        nameof(User.TelegramId),
        nameof(User.TelegramUrl)
    ];

    [Fact]
    public void FilterColumnSelector_GetColumns_ForUser_ExcludesSensitiveIdentityFields()
    {
        using var dbContext = GetDatabaseContext();
        var userEntityType = dbContext.Model.FindEntityType(typeof(User))!;

        var columns = FilterColumnSelector.GetColumns(userEntityType)
            .Select(c => c.ToArray())
            .ToArray();

        var actualPaths = columns.Select(c => c.GetActualPath()).ToArray();
        var readablePaths = columns.Select(c => c.GetReadablePath()).ToArray();

        foreach (var field in SensitiveIdentityFields)
        {
            actualPaths.Should().NotContain(field);
            readablePaths.Should().NotContain(field);
        }

        actualPaths.Should().Contain(nameof(User.UserName));
    }

    [Fact]
    public void SortColumnSelector_GetColumns_ForUser_ExcludesSensitiveIdentityFields()
    {
        using var dbContext = GetDatabaseContext();
        var userEntityType = dbContext.Model.FindEntityType(typeof(User))!;

        var columns = SortColumnSelector.GetColumns(userEntityType)
            .Select(c => c.ToArray())
            .ToArray();

        var actualPaths = columns.Select(c => c.GetActualPath()).ToArray();
        var readablePaths = columns.Select(c => c.GetReadablePath()).ToArray();

        foreach (var field in SensitiveIdentityFields)
        {
            actualPaths.Should().NotContain(field);
            readablePaths.Should().NotContain(field);
        }

        actualPaths.Should().Contain(nameof(User.UserName));
    }

    [Fact]
    public void ColumnSelectors_GetColumns_ForComment_ExcludeSensitiveUserNavigationFields()
    {
        using var dbContext = GetDatabaseContext();
        var commentEntityType = dbContext.Model.FindEntityType(typeof(Comment))!;

        var filterActualPaths = FilterColumnSelector.GetColumns(commentEntityType)
            .Select(c => c.GetActualPath())
            .ToArray();
        var sortActualPaths = SortColumnSelector.GetColumns(commentEntityType)
            .Select(c => c.GetActualPath())
            .ToArray();

        foreach (var field in SensitiveIdentityFields)
        {
            var navPath = $"{nameof(Comment.User)}.{field}";
            filterActualPaths.Should().NotContain(navPath);
            sortActualPaths.Should().NotContain(navPath);
        }

        filterActualPaths.Should().Contain($"{nameof(Comment.User)}.{nameof(User.UserName)}");
        sortActualPaths.Should().Contain($"{nameof(Comment.User)}.{nameof(User.UserName)}");
    }

    [Theory]
    [InlineData("NonExistentColumn")]
    [InlineData(nameof(User.PasswordHash))]
    [InlineData(nameof(User.SecurityStamp))]
    public async Task CrudRepository_Filter_RejectsInvalidOrSensitiveColumnName_WithCleanErrorMessage(
        string invalidColumn)
    {
        using var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);

        var pagination = new FilterPagination
        {
            Filters =
            [
                [new Filter("test", invalidColumn, FilterType.Strict)]
            ]
        };

        var act = async () => await userRepository.GetAllAsync(pagination, CancellationToken);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"Columns [{invalidColumn}] are not valid for {typeof(User)} filter");
    }

    [Fact]
    public async Task CrudRepository_Filter_RejectsValidColumnWithUnsupportedFilterType()
    {
        using var dbContext = GetDatabaseContext();
        var tagEntityType = dbContext.Model.FindEntityType(typeof(Tag))!;
        var alisesColumn = FilterColumnSelector.GetColumns(tagEntityType)
            .Select(c => c.ToArray())
            .First(c => c.GetActualPath() == nameof(Tag.Alises));
        var readablePath = alisesColumn.GetReadablePath();

        FilterColumnSelector.IsColumnValidByReadablePath(tagEntityType, readablePath).Should().BeTrue();
        FilterColumnSelector.GetFilterTypes(alisesColumn.GetProperty().ClrType)
            .Should().NotContain(FilterType.Bigger);

        var tagRepository = new TagRepository(dbContext);
        var pagination = new FilterPagination
        {
            Filters =
            [
                [new Filter("a", readablePath, FilterType.Bigger)]
            ]
        };

        var act = async () => await tagRepository.GetAllAsync(pagination, CancellationToken);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"Columns [{readablePath}] are not valid for {typeof(Tag)} filter");
    }

    [Fact]
    public async Task CrudRepository_Filter_AcceptsValidColumnWithSupportedFilterType()
    {
        using var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);

        var pagination = new FilterPagination
        {
            Filters =
            [
                [new Filter("testuser", nameof(User.UserName), FilterType.Strict)]
            ]
        };

        var result = await userRepository.GetAllAsync(pagination, CancellationToken);

        result.Should().NotBeNull();
        result.Total.Should().Be(0);
    }
}
