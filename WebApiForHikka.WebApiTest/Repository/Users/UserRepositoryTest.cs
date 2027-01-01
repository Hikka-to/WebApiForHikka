using FluentAssertions;
using WebApiForHikka.Constants.Models.Users;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.EfPersistence.Repositories;
using WebApiForHikka.SharedModels.Models.WithoutSeoAddition;
using WebApiForHikka.Test.Shared;

namespace WebApiForHikka.Test.Repository.Users;

public class UserRepositoryTest : SharedTest
{
    private const string PlaintextPassword = "SecurePassword123!";

    [Fact]
    public async Task UserRepository_AuthenticateUserAsync_ReturnsUser()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var roleManager = GetRoleManager(dbContext);
        var role = await roleManager.FindByNameAsync(UserStringConstants.UserRole);
        var testUser = GetUserModels.GetSample();

        await userRepository.RegisterAsync(new User
        {
            UserSetting = testUser.UserSetting,
            UserName = testUser.UserName,
            Email = testUser.Email,
            Roles = [role!],
            StatusIcon = testUser.StatusIcon,
            AllowAdult = testUser.AllowAdult,
            LastSeenAt = testUser.LastSeenAt,
            UpdatedAt = testUser.UpdatedAt,
            CreatedAt = testUser.CreatedAt
        }, PlaintextPassword, CancellationToken);

        // Act
        var result =
            await userRepository.AuthenticateUserAsync(testUser.Email, PlaintextPassword, CancellationToken);

        // Assert
        result.Should().NotBeNull();
        result!.Email.Should().Be(testUser.Email);
    }

    [Fact]
    public async Task UserRepository_AuthenticateUserWithAdminRoleAsync_ReturnsUser()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var roleManager = GetRoleManager(dbContext);
        var role = await roleManager.FindByNameAsync(UserStringConstants.AdminRole);
        var testUser = GetUserModels.GetSample();

        await userRepository.RegisterAsync(new User
        {
            UserSetting = testUser.UserSetting,
            UserName = testUser.UserName,
            Email = testUser.Email,
            Roles = [role!],
            StatusIcon = testUser.StatusIcon,
            AllowAdult = testUser.AllowAdult,
            LastSeenAt = testUser.LastSeenAt,
            UpdatedAt = testUser.UpdatedAt,
            CreatedAt = testUser.CreatedAt
        }, PlaintextPassword, CancellationToken);

        // Act
        var result =
            await userRepository.AuthenticateUserWithAdminRoleAsync(testUser.Email, PlaintextPassword,
                CancellationToken);

        // Assert
        result.Should().NotBeNull();
        result!.Email.Should().Be(testUser.Email);
        result.Roles.Should().Contain(role!);
    }

    [Fact]
    public async Task UserRepository_AuthenticateUserWithAdminRoleAsync_ReturnsNull()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var roleManager = GetRoleManager(dbContext);
        var role = await roleManager.FindByNameAsync(UserStringConstants.UserRole);
        var testUser = GetUserModels.GetSample();

        await userRepository.RegisterAsync(new User
        {
            UserSetting = testUser.UserSetting,
            UserName = testUser.UserName,
            Email = testUser.Email,
            Roles = [role!],
            StatusIcon = testUser.StatusIcon,
            AllowAdult = testUser.AllowAdult,
            LastSeenAt = testUser.LastSeenAt,
            UpdatedAt = testUser.UpdatedAt,
            CreatedAt = testUser.CreatedAt
        }, PlaintextPassword, CancellationToken);

        // Act
        var result =
            await userRepository.AuthenticateUserWithAdminRoleAsync(testUser.Email, PlaintextPassword,
                CancellationToken);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UserRepository_RegisterAsync_HashesPasswordAndNeverStoresPlaintext()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var testUser = GetUserModels.GetSample();
        testUser.PasswordHash = null;

        // Act
        var id = await userRepository.RegisterAsync(testUser, PlaintextPassword, CancellationToken);

        // Assert
        var persistedUser = await userRepository.GetAsync(id, CancellationToken);
        persistedUser.Should().NotBeNull();
        persistedUser!.PasswordHash.Should().NotBeNullOrWhiteSpace();
        persistedUser.PasswordHash.Should().NotBe(PlaintextPassword);
        (await userManager.CheckPasswordAsync(persistedUser, PlaintextPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task UserRepository_AuthenticateUserAsync_RejectsBannedUser()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var roleManager = GetRoleManager(dbContext);
        var bannedRole = await roleManager.FindByNameAsync(UserStringConstants.BannedRole);
        var testUser = GetUserModels.GetSample();
        testUser.Roles = [bannedRole!];

        await userRepository.RegisterAsync(testUser, PlaintextPassword, CancellationToken);

        // Act
        var result = await userRepository.AuthenticateUserAsync(testUser.Email, PlaintextPassword, CancellationToken);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UserRepository_AuthenticateUserWithAdminRoleAsync_RejectsBannedAdmin()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var roleManager = GetRoleManager(dbContext);
        var adminRole = await roleManager.FindByNameAsync(UserStringConstants.AdminRole);
        var bannedRole = await roleManager.FindByNameAsync(UserStringConstants.BannedRole);
        var testUser = GetUserModels.GetSample();
        testUser.Roles = [adminRole!, bannedRole!];

        await userRepository.RegisterAsync(testUser, PlaintextPassword, CancellationToken);

        // Act
        var result =
            await userRepository.AuthenticateUserWithAdminRoleAsync(testUser.Email, PlaintextPassword,
                CancellationToken);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UserRepository_AuthenticateUserAsync_TracksFailedAttemptsLocksOutAndResetsOnSuccess()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var testUser = GetUserModels.GetSample();

        var userId = await userRepository.RegisterAsync(testUser, PlaintextPassword, CancellationToken);

        // Act & Assert: 1 failed attempt increments count, then successful login resets it
        (await userRepository.AuthenticateUserAsync(testUser.Email, "WrongPassword!", CancellationToken)).Should()
            .BeNull();
        var afterOneFailure = await userRepository.GetAsync(userId, CancellationToken);
        afterOneFailure!.AccessFailedCount.Should().Be(1);

        var successResult =
            await userRepository.AuthenticateUserAsync(testUser.Email, PlaintextPassword, CancellationToken);
        successResult.Should().NotBeNull();
        (await userRepository.GetAsync(userId, CancellationToken))!.AccessFailedCount.Should().Be(0);

        // Exhaust max failed access attempts (default 5) to trigger lockout
        for (var i = 0; i < 5; i++)
            (await userRepository.AuthenticateUserAsync(testUser.Email, "WrongPassword!", CancellationToken)).Should()
                .BeNull();

        var lockedOutUser = await userRepository.GetAsync(userId, CancellationToken);
        (await userManager.IsLockedOutAsync(lockedOutUser!)).Should().BeTrue();

        // Even with the correct password, locked-out user must be rejected
        (await userRepository.AuthenticateUserAsync(testUser.Email, PlaintextPassword, CancellationToken)).Should()
            .BeNull();
    }

    [Fact]
    public async Task UserRepository_CheckIfUserWithTheEmailIsAlreadyExistAsync_IsCaseInsensitive()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var testUser = GetUserModels.GetSample();

        await userRepository.RegisterAsync(testUser, PlaintextPassword, CancellationToken);

        // Act
        var result =
            await userRepository.CheckIfUserWithTheEmailIsAlreadyExistAsync(testUser.Email.ToUpperInvariant(),
                CancellationToken);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void UserRepository_CheckIfUserWithTheEmailIsAlreadyExist_IsCaseInsensitive()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var testUser = GetUserModels.GetSample();

#pragma warning disable xUnit1031
        userRepository.RegisterAsync(testUser, PlaintextPassword, CancellationToken).Wait();
#pragma warning restore xUnit1031

        // Act
        var result = userRepository.CheckIfUserWithTheEmailIsAlreadyExist(testUser.Email.ToUpperInvariant());

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task UserRepository_CheckIfUserWithTheUserNameIsAlreadyExistAsync_IsCaseInsensitive()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var testUser = GetUserModels.GetSample();

        await userRepository.RegisterAsync(testUser, PlaintextPassword, CancellationToken);

        // Act
        var result =
            await userRepository.CheckIfUserWithTheUserNameIsAlreadyExistAsync(testUser.UserName!.ToUpperInvariant(),
                CancellationToken);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void UserRepository_CheckIfUserWithTheUserNameIsAlreadyExist_IsCaseInsensitive()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var testUser = GetUserModels.GetSample();

#pragma warning disable xUnit1031
        userRepository.RegisterAsync(testUser, PlaintextPassword, CancellationToken).Wait();
#pragma warning restore xUnit1031

        // Act
        var result = userRepository.CheckIfUserWithTheUserNameIsAlreadyExist(testUser.UserName!.ToUpperInvariant());

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task UserRepository_AddAsync_AddsUserAndReturnsId()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var testUser = GetUserModels.GetSample();

        // Act
        var result = await userRepository.AddAsync(testUser, CancellationToken);

        // Assert
        result.Should().NotBeEmpty();
        var addedUser = await userRepository.GetAsync(result, CancellationToken);
        addedUser.Should().NotBeNull();
        addedUser!.Email.Should().Be(testUser.Email);
    }

    [Fact]
    public async Task UserRepository_UpdateAsync_UpdatesProfileWithoutWipingIdentityCredentials()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var testUser = GetUserModels.GetSample();

        var addedUserId = await userRepository.RegisterAsync(testUser, PlaintextPassword, CancellationToken);
        var originalUser = await userRepository.GetAsync(addedUserId, CancellationToken);
        var originalPasswordHash = originalUser!.PasswordHash;
        var originalSecurityStamp = originalUser.SecurityStamp;
        var originalUserName = originalUser.UserName;

        var updatePayload = new User
        {
            Id = addedUserId,
            Email = "updated.email@example.com",
            Name = "Updated Name",
            Description = "Updated bio",
            AvatarPath = "/avatars/updated.png",
            BackdropPath = "/backdrops/updated.png",
            StatusIcon = "✨",
            StatusText = "Updated status",
            AllowAdult = true,
            LastSeenAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow.AddDays(-10),
            UserSetting = originalUser.UserSetting,
            PasswordHash = null,
            SecurityStamp = null
        };

        // Act
        await userRepository.UpdateAsync(updatePayload, CancellationToken);

        // Assert
        var updatedUserResult = await userRepository.GetAsync(addedUserId, CancellationToken);
        updatedUserResult.Should().NotBeNull();
        updatedUserResult!.Email.Should().Be("updated.email@example.com");
        updatedUserResult.NormalizedEmail.Should().Be(userManager.NormalizeEmail("updated.email@example.com"));
        updatedUserResult.Name.Should().Be("Updated Name");
        updatedUserResult.Description.Should().Be("Updated bio");
        updatedUserResult.AvatarPath.Should().Be("/avatars/updated.png");
        updatedUserResult.BackdropPath.Should().Be("/backdrops/updated.png");
        updatedUserResult.PasswordHash.Should().Be(originalPasswordHash);
        updatedUserResult.SecurityStamp.Should().Be(originalSecurityStamp);
        updatedUserResult.UserName.Should().Be(originalUserName);

        var authenticated =
            await userRepository.AuthenticateUserAsync("updated.email@example.com", PlaintextPassword,
                CancellationToken);
        authenticated.Should().NotBeNull();
        authenticated!.Id.Should().Be(addedUserId);
    }

    [Fact]
    public async Task UserRepository_DeleteAsync_DeletesUser()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var testUser = GetUserModels.GetSample();

        var addedUserId = await userRepository.AddAsync(testUser, CancellationToken);

        // Act
        await userRepository.DeleteAsync(addedUserId, CancellationToken);

        // Assert
        var deletedUser = await userRepository.GetAsync(addedUserId, CancellationToken);
        deletedUser.Should().BeNull();
    }

    [Fact]
    public async Task UserRepository_GetAsync_ReturnsUserById()
    {
        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var testUser = GetUserModels.GetSample();

        var addedUserId = await userRepository.AddAsync(testUser, CancellationToken);

        // Act
        var result = await userRepository.GetAsync(addedUserId, CancellationToken);

        // Assert
        result.Should().NotBeNull();
        result!.Email.Should().Be(testUser.Email);
    }
}