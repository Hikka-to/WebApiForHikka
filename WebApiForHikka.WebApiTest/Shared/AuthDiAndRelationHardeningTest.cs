using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using WebApiForHikka.WebApi.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Moq;
using Npgsql;
using Swashbuckle.AspNetCore.SwaggerGen;
using WebApiForHikka.Application.Relation.TagAnimes;
using WebApiForHikka.Application.Shared;
using WebApiForHikka.Application.WithSeoAddition.Tags;
using WebApiForHikka.Constants.AppSettings;
using WebApiForHikka.Constants.Controllers;
using WebApiForHikka.Constants.Models.Users;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.Domain.Models.Relation;
using WebApiForHikka.Domain.Models.WithSeoAddition;
using WebApiForHikka.SharedFunction.JwtTokenFactories;
using WebApiForHikka.SharedModels.Models.WithoutSeoAddition;
using WebApiForHikka.WebApi.Controllers.ControllersWithSeoAddition;
using WebApiForHikka.WebApi.Controllers.ControllersWithSeoAddition.Animes;
using WebApiForHikka.WebApi.Conventions;
using WebApiForHikka.WebApi.Extensions;
using WebApiForHikka.WebApi.SwaggerFilters;

namespace WebApiForHikka.Test.Shared;

public class AuthDiAndRelationHardeningTest
{
    [Theory]
    [InlineData(new[] { UserStringConstants.AdminRole }, true)]
    [InlineData(new[] { UserStringConstants.AdminRole, UserStringConstants.UserRole }, true)]
    [InlineData(new[] { UserStringConstants.AdminRole, UserStringConstants.BannedRole }, false)]
    [InlineData(new[] { UserStringConstants.UserRole }, false)]
    public async Task CanAccessOnlyAdmin_EvaluatesRolesCorrectly(string[] roles, bool expectedSucceeded)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPolicies();
        await using var provider = services.BuildServiceProvider();

        var authorizationService = provider.GetRequiredService<IAuthorizationService>();
        var claims = roles.Select(role => new Claim(ClaimTypes.Role, role));
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        var result = await authorizationService.AuthorizeAsync(
            principal,
            resource: null,
            policyName: ControllerStringConstants.CanAccessOnlyAdmin);

        result.Succeeded.Should().Be(expectedSucceeded);
    }

    [Fact]
    public void AddIdentity_SetsPasswordRequiredLengthToEight()
    {
        var services = new ServiceCollection();
        services.AddIdentity();
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<IdentityOptions>>().Value;

        options.Password.RequiredLength.Should().Be(8);
    }

    [Fact]
    public void AddDatabase_RegistersNpgsqlDataSourceAsSingleton()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"ConnectionStrings:{AppSettingsStringConstants.DefaultConnection}"] =
                    "Host=localhost;Port=5432;Database=hikka_test;Username=postgres;Password=postgres"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddDatabase(config);

        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(NpgsqlDataSource));
        descriptor.Should().NotBeNull();
        descriptor!.Lifetime.Should().Be(ServiceLifetime.Singleton);
        descriptor.ImplementationInstance.Should().BeAssignableTo<NpgsqlDataSource>();

        ((IDisposable)descriptor.ImplementationInstance!).Dispose();
    }

    [Fact]
    public void AddBaseClassArchitecture_DeterministicallySelectsMostSpecificInterface()
    {
        var services = new ServiceCollection();
        services.AddBaseClassArchitecture(typeof(CrudService<,>), typeof(ICrudService<>));

        var tagServiceRegistrations = services.Where(d => d.ImplementationType == typeof(TagService)).ToList();
        tagServiceRegistrations.Should().ContainSingle();
        tagServiceRegistrations[0].ServiceType.Should().Be(typeof(ITagService));
    }

    [Fact]
    public async Task JwtTokenFactory_SetsIssuerAudienceAndUniqueJti()
    {
        var user = GetUserModels.GetSample();
        user.Id = Guid.NewGuid();

        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<User>>();
        claimsFactory
            .Setup(f => f.CreateAsync(user))
            .ReturnsAsync(new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email)
            ])));

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [AppSettingsStringConstants.JwtKey] = "SuperSecretTestSigningKey1234567890!",
                [AppSettingsStringConstants.JwtIssuer] = "hikka-test-issuer",
                [AppSettingsStringConstants.JwtAudience] = "hikka-test-audience"
            })
            .Build();

        var factory = new JwtTokenFactory(claimsFactory.Object);

        var token1 = await factory.GetJwtTokenAsync(user, config);
        var token2 = await factory.GetJwtTokenAsync(user, config);

        var handler = new JwtSecurityTokenHandler();
        var jwt1 = handler.ReadJwtToken(token1);
        var jwt2 = handler.ReadJwtToken(token2);

        jwt1.Issuer.Should().Be("hikka-test-issuer");
        jwt1.Audiences.Should().ContainSingle().Which.Should().Be("hikka-test-audience");
        jwt1.Claims.Count(c => c.Type == JwtRegisteredClaimNames.Iss).Should().Be(1);
        jwt1.Claims.Count(c => c.Type == JwtRegisteredClaimNames.Aud).Should().Be(1);

        var jti1 = jwt1.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Jti).Value;
        var jti2 = jwt2.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Jti).Value;
        Guid.TryParse(jti1, out _).Should().BeTrue();
        Guid.TryParse(jti2, out _).Should().BeTrue();
        jti1.Should().NotBe(jti2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task JwtTokenFactory_ThrowsWhenJwtKeyIsMissingOrWhitespace(string? jwtKey)
    {
        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<User>>();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [AppSettingsStringConstants.JwtKey] = jwtKey,
                [AppSettingsStringConstants.JwtIssuer] = "hikka-test-issuer",
                [AppSettingsStringConstants.JwtAudience] = "hikka-test-audience"
            })
            .Build();

        var factory = new JwtTokenFactory(claimsFactory.Object);

        var act = () => factory.GetJwtTokenAsync(GetUserModels.GetSample(), config);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*{AppSettingsStringConstants.JwtKey}*");
    }

    [Fact]
    public void RelationControllerModelConvention_PreservesBindingSourcePathAndRenamesParameters()
    {
        var controllerType = typeof(TagAnimeController).GetTypeInfo();
        var createMethod = typeof(TagAnimeController).GetMethod(nameof(TagAnimeController.Create))!;

        var controllerModel = new ControllerModel(controllerType, Array.Empty<object>());
        var actionModel = new ActionModel(createMethod, Array.Empty<object>())
        {
            Controller = controllerModel
        };
        actionModel.Selectors.Add(new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel
            {
                Template = "[firstModel]/{firstId:Guid}/[secondModel]/{secondId:Guid}"
            }
        });

        var firstParamInfo = createMethod.GetParameters()[0];
        var secondParamInfo = createMethod.GetParameters()[1];

        var firstParam = new ParameterModel(firstParamInfo, Array.Empty<object>())
        {
            ParameterName = "firstId",
            BindingInfo = new BindingInfo { BindingSource = BindingSource.Path }
        };
        var secondParam = new ParameterModel(secondParamInfo, Array.Empty<object>())
        {
            ParameterName = "secondId",
            BindingInfo = null
        };

        actionModel.Parameters.Add(firstParam);
        actionModel.Parameters.Add(secondParam);
        controllerModel.Actions.Add(actionModel);

        var convention = new RelationControllerModelConvention();
        convention.Apply(controllerModel);

        actionModel.Selectors[0].AttributeRouteModel!.Template
            .Should().Be("[firstModel]/{tagId:Guid}/[secondModel]/{animeId:Guid}");
        firstParam.BindingInfo!.BinderModelName.Should().Be("tagId");
        firstParam.BindingInfo.BindingSource.Should().Be(BindingSource.Path);
        secondParam.BindingInfo!.BinderModelName.Should().Be("animeId");
        secondParam.BindingInfo.BindingSource.Should().Be(BindingSource.Path);
    }

    [Fact]
    public async Task RelationCrudController_Create_Returns404WhenModelsDoNotExist_And422WhenModelStateInvalid()
    {
        var service = new Mock<ITagAnimeRelationService>();
        service.Setup(s => s.CheckIfModelsWithThisIdsExist(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .Returns(false);

        var controller = new TagAnimeController(
            service.Object,
            Mock.Of<IHikkaMapper>(),
            new HttpContextAccessor());

        var notFoundResult = await controller.Create(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None)
            as ObjectResult;
        notFoundResult.Should().NotBeNull();
        notFoundResult!.StatusCode.Should().Be(404);

        controller.ModelState.AddModelError("firstId", "Invalid id");
        var unprocessableResult = await controller.Create(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None)
            as ObjectResult;
        unprocessableResult.Should().NotBeNull();
        unprocessableResult!.StatusCode.Should().Be(422);
    }

    [Fact]
    public void RelationCrudControllerSwaggerFilter_HandlesDefaultStatusCodeAndDocumentsGuidForCreate()
    {
        var methodInfo = typeof(TagAnimeController).GetMethod(nameof(TagAnimeController.Create))!;
        var context = CreateOperationFilterContext(methodInfo);
        var operation = new OpenApiOperation
        {
            Responses = new OpenApiResponses
            {
                ["default"] = new OpenApiResponse { Description = "Default error" },
                ["200"] = new OpenApiResponse { Description = "Success" }
            }
        };

        var filter = new RelationCrudControllerResponseTypesOperationFilter();
        var act = () => filter.Apply(operation, context);

        act.Should().NotThrow();
        operation.Responses.Should().ContainKey("200");
        operation.Responses["200"].Content["application/json"].Schema.Format.Should().Be("uuid");
        operation.Responses.Should().ContainKey("404");
        operation.Responses.Should().ContainKey("422");
    }

    [Fact]
    public void CrudControllerSwaggerFilter_HandlesDefaultStatusCodeWithoutThrowing()
    {
        var methodInfo = typeof(TagController).GetMethod(nameof(TagController.Get))!;
        var context = CreateOperationFilterContext(methodInfo);
        var operation = new OpenApiOperation
        {
            Responses = new OpenApiResponses
            {
                ["default"] = new OpenApiResponse { Description = "Default error" },
                ["200"] = new OpenApiResponse { Description = "Success" }
            }
        };

        var filter = new CrudControllerResponseTypesOperationFilter();
        var act = () => filter.Apply(operation, context);

        act.Should().NotThrow();
        operation.Responses.Should().ContainKey("200");
        operation.Responses.Should().ContainKey("422");
    }

    private static OperationFilterContext CreateOperationFilterContext(MethodInfo methodInfo)
    {
        var apiDescription = new ApiDescription
        {
            ActionDescriptor = new ControllerActionDescriptor
            {
                MethodInfo = methodInfo,
                ControllerTypeInfo = methodInfo.DeclaringType!.GetTypeInfo()
            }
        };
        var schemaGenerator = new SchemaGenerator(
            new SchemaGeneratorOptions(),
            new JsonSerializerDataContractResolver(new JsonSerializerOptions()));
        return new OperationFilterContext(
            apiDescription,
            schemaGenerator,
            new SchemaRepository(),
            methodInfo);
    }
}
