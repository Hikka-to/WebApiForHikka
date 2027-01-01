using System.Reflection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.SwaggerGen;
using WebApiForHikka.Dtos.ResponseDto;
using WebApiForHikka.Dtos.Shared;
using WebApiForHikka.SharedFunction.Extensions;
using WebApiForHikka.WebApi.Shared;

namespace WebApiForHikka.WebApi.SwaggerFilters;

public class CrudControllerResponseTypesOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (!context.ApiDescription.TryGetMethodInfo(out var methodInfo) ||
            methodInfo.DeclaringType == null ||
            !methodInfo.DeclaringType.TryGetSubclassType(typeof(CrudController<,,,,>), out var crudController)) return;

        var getDtoType = crudController.GetGenericArguments()[0];

        var responseAttributes = methodInfo.GetCustomAttributes<SwaggerResponseAttribute>().ToArray();
        
        var responses = new Dictionary<string, Action>()
        {
            ["Create"] = () =>
            {
                Response("200", "Created", typeof(CreateResponseDto));
                Response("400", "Bad Request", typeof(string));
                Response("401", "Unauthorized");
                Response("422", "Model Validation Error",
                    typeof(IDictionary<string, IEnumerable<string>>));
            },
            ["Delete"] = () =>
            {
                Response("204", "Deleted");
                Response("401", "Unauthorized");
                Response("422", "Model Validation Error",
                    typeof(IDictionary<string, IEnumerable<string>>));
            },
            ["Get"] = () =>
            {
                Response("200", "Ok", getDtoType);
                Response("401", "Unauthorized");
                Response("404", "Not Found");
                Response("422", "Model Validation Error",
                    typeof(IDictionary<string, IEnumerable<string>>));
            },
            ["GetAll"] = () =>
            {
                Response("200", "Ok", typeof(ReturnPageDto<>).MakeGenericType(getDtoType));
                Response("401", "Unauthorized");
                Response("422", "Model Validation Error",
                    typeof(IDictionary<string, IEnumerable<string>>));
            },
            ["Put"] = () =>
            {
                Response("204", "Updated");
                Response("401", "Unauthorized");
                Response("404", "Not Found", typeof(string));
                Response("422", "Model Validation Error",
                    typeof(IDictionary<string, IEnumerable<string>>));
            }
        };

        if (!responses.TryGetValue(methodInfo.Name, out var responseAction)) return;

        foreach (var (statusCode, _) in operation.Responses.ToDictionary())
        {
            if (int.TryParse(statusCode, out var parsed) && responseAttributes.Any(a => a.StatusCode == parsed)) continue;
            operation.Responses.Remove(statusCode);
        }

        responseAction();

        return;

        void Response(string responseCode, string description, Type? responseType = null)
        {
            if (int.TryParse(responseCode, out var parsed) && responseAttributes.Any(a => a.StatusCode == parsed)) return;

            if (responseType == null)
                operation.Responses[responseCode] = new OpenApiResponse
                {
                    Description = description
                };
            else
                operation.Responses[responseCode] = new OpenApiResponse
                {
                    Description = description,
                    Content =
                    {
                        ["application/json"] = new OpenApiMediaType
                        {
                            Schema = context.SchemaGenerator.GenerateSchema(responseType, context.SchemaRepository)
                        }
                    }
                };
        }
    }
}