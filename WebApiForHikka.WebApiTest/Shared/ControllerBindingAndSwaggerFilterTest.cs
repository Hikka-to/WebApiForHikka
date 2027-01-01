using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using WebApiForHikka.WebApi.Controllers.ControllersWithoutSeoAddition;
using WebApiForHikka.WebApi.Controllers.ControllersWithSeoAddition.Animes;
using WebApiForHikka.WebApi.Controllers.ControllersWithSeoAddition.Characters;
using WebApiForHikka.WebApi.SwaggerFilters;

namespace WebApiForHikka.Test.Shared;

public class ControllerBindingAndSwaggerFilterTest
{
    [Theory]
    [InlineData(typeof(AnimeController))]
    [InlineData(typeof(AnimeBackdropController))]
    [InlineData(typeof(EpisodeImageController))]
    [InlineData(typeof(CharacterController))]
    public void OverriddenGetAll_HasFromBodyAttributeOnPaginationParameter(Type controllerType)
    {
        var method = controllerType.GetMethod("GetAll");
        method.Should().NotBeNull();

        var firstParam = method!.GetParameters().FirstOrDefault();
        firstParam.Should().NotBeNull();
        firstParam!.GetCustomAttributes(typeof(FromBodyAttribute), false)
            .Should().NotBeEmpty($"{controllerType.Name}.GetAll must bind paginationDto with [FromBody]");
    }

    [Fact]
    public void ColumnSelectorOperationFilter_NullRequestBody_DoesNotThrow()
    {
        var services = new ServiceCollection().BuildServiceProvider();
        var filter = new ColumnSelectorOperationFilter(services);

        var methodInfo = typeof(AnimeController).GetMethod("GetAll")!;
        var apiDescription = new ApiDescription
        {
            ActionDescriptor = new ControllerActionDescriptor
            {
                MethodInfo = methodInfo
            }
        };

        var operation = new OpenApiOperation { RequestBody = null };
        var context = new OperationFilterContext(
            apiDescription,
            schemaRegistry: null!,
            schemaRepository: new SchemaRepository(),
            methodInfo: methodInfo);

        var act = () => filter.Apply(operation, context);
        act.Should().NotThrow();
    }
}
