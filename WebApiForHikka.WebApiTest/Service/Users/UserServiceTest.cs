using FluentAssertions;
using Moq;
using WebApiForHikka.Application.Users;
using WebApiForHikka.Constants.Models.Users;
using WebApiForHikka.EfPersistence.Repositories;
using WebApiForHikka.SharedFunction.Helpers.FileHelper;
using WebApiForHikka.SharedModels.Models.WithoutSeoAddition;
using WebApiForHikka.Test.Shared;

namespace WebApiForHikka.Test.Service.Users;

public class UserServiceTest : SharedTest
{
    private const string PlaintextPassword = "SecurePassword123!";

    [Fact]
    public async Task UserService_AuthenticateUserAsync_ReturnsUser()
    {
        var fileHelperMock = new Mock<IFileHelper>();
        fileHelperMock.Setup(m => m.DeleteFile(It.IsAny<string[]>(), It.IsAny<string>()));

        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var userService = new UserService(userRepository, fileHelperMock.Object);

        var testUser = GetUserModels.GetSample();
        await userService.RegisterUserAsync(testUser, PlaintextPassword, CancellationToken);

        // Act
        var result = await userService.AuthenticateUserAsync(testUser.Email, PlaintextPassword, CancellationToken);

        // Assert
        result.Should().NotBeNull();
        result!.Email.Should().Be(testUser.Email);
    }

    [Fact]
    public async Task UserService_AuthenticateUserWithAdminRoleAsync_ReturnsUser()
    {
        var fileHelperMock = new Mock<IFileHelper>();
        fileHelperMock.Setup(m => m.DeleteFile(It.IsAny<string[]>(), It.IsAny<string>()));

        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var userService = new UserService(userRepository, fileHelperMock.Object);
        var roleManager = GetRoleManager(dbContext);
        var role = await roleManager.FindByNameAsync(UserStringConstants.AdminRole);

        var testUser = GetUserModels.GetSample();
        testUser.Roles = [role!];

        await userService.RegisterUserAsync(testUser, PlaintextPassword, CancellationToken);

        // Act
        var result =
            await userService.AuthenticateUserWithAdminRoleAsync(testUser.Email, PlaintextPassword,
                CancellationToken);

        // Assert
        result.Should().NotBeNull();
        result!.Email.Should().Be(testUser.Email);
        result.Roles.Should().Contain(role!);
    }

    [Fact]
    public async Task UserService_AuthenticateUserWithAdminRoleAsync_ReturnsNull()
    {
        var fileHelperMock = new Mock<IFileHelper>();
        fileHelperMock.Setup(m => m.DeleteFile(It.IsAny<string[]>(), It.IsAny<string>()));

        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var userService = new UserService(userRepository, fileHelperMock.Object);
        var testUser = GetUserModels.GetSample();
        await userService.RegisterUserAsync(testUser, PlaintextPassword, CancellationToken);

        // Act
        var regularAuth =
            await userService.AuthenticateUserAsync(testUser.Email, PlaintextPassword, CancellationToken);
        var result =
            await userService.AuthenticateUserWithAdminRoleAsync(testUser.Email, PlaintextPassword,
                CancellationToken);

        // Assert
        regularAuth.Should().NotBeNull();
        result.Should().BeNull();
    }

    [Fact]
    public async Task UserService_CheckIfUserWithTheEmailIsAlreadyExistAsync_ReturnsTrue()
    {
        var fileHelperMock = new Mock<IFileHelper>();
        fileHelperMock.Setup(m => m.DeleteFile(It.IsAny<string[]>(), It.IsAny<string>()));

        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var userService = new UserService(userRepository, fileHelperMock.Object);

        var testUser = GetUserModels.GetSample();

        await userService.RegisterUserAsync(testUser, PlaintextPassword, CancellationToken);

        // Act
        var result =
            await userService.CheckIfUserWithTheEmailIsAlreadyExistAsync(testUser.Email, CancellationToken);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void UserService_CheckIfUserWithTheEmailIsAlreadyExist_ReturnsTrue()
    {
        var fileHelperMock = new Mock<IFileHelper>();
        fileHelperMock.Setup(m => m.DeleteFile(It.IsAny<string[]>(), It.IsAny<string>()));

        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var userService = new UserService(userRepository, fileHelperMock.Object);
        var testUser = GetUserModels.GetSample();

#pragma warning disable xUnit1031
        userService.RegisterUserAsync(testUser, PlaintextPassword, CancellationToken).Wait();
#pragma warning restore xUnit1031

        // Act
        var result = userService.CheckIfUserWithTheEmailIsAlreadyExist(testUser.Email);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task UserService_RegistrateUserAsync_ReturnsUser()
    {
        var fileHelperMock = new Mock<IFileHelper>();
        fileHelperMock.Setup(m => m.DeleteFile(It.IsAny<string[]>(), It.IsAny<string>()));

        // Arrange
        var dbContext = GetDatabaseContext();
        var userManager = GetUserManager(dbContext);
        var userRepository = new UserRepository(dbContext, userManager);
        var userService = new UserService(userRepository, fileHelperMock.Object);

        var testUser = GetUserModels.GetSample();
        testUser.PasswordHash = null;
        await userService.RegisterUserAsync(testUser, PlaintextPassword, CancellationToken);

        // Act
        var result =
            await userService.AuthenticateUserAsync(testUser.Email, PlaintextPassword, CancellationToken);

        // Assert
        result.Should().NotBeNull();
        result!.Email.Should().Be(testUser.Email);
        result.PasswordHash.Should().NotBe(PlaintextPassword);
    }
}