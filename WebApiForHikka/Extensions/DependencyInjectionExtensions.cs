using WebApiForHikka.Application.Shared;
using WebApiForHikka.EfPersistence.Repositories;
using WebApiForHikka.SharedFunction.Extensions;
using WebApiForHikka.SharedFunction.Helpers.ColorHelper;
using WebApiForHikka.SharedFunction.Helpers.FileHelper;
using WebApiForHikka.SharedFunction.Helpers.LinkFactory;
using WebApiForHikka.SharedFunction.JwtTokenFactories;

namespace WebApiForHikka.WebApi.Extensions;

public static class DependencyInjectionExtensions
{
    public static void AddBaseClassArchitecture(this IServiceCollection services, Type baseClass,
        Type baseInterface)
    {
        foreach (var service in baseClass.Assembly.GetTypes().Where(t =>
                     !t.IsAbstract &&
                     !t.IsGenericTypeDefinition &&
                     t.GenericIsSubclassOf(baseClass)))
        {
            var matchingInterfaces = service.GetInterfaces()
                .Where(i => i.GetInterfaces().Any(si =>
                    si.IsGenericType
                    && si.GetGenericTypeDefinition() == baseInterface))
                .ToArray();

            var interfaceType = matchingInterfaces
                .Where(candidate => !matchingInterfaces.Any(other => other != candidate && candidate.IsAssignableFrom(other)))
                .OrderByDescending(i => i.GetInterfaces().Length)
                .ThenBy(i => i.FullName, StringComparer.Ordinal)
                .First();
            services.AddScoped(interfaceType, service);
        }
    }

    public static void AddApplication(this IServiceCollection services,
        IConfiguration configuration)
    {
        //Repositories
        services.AddBaseClassArchitecture(typeof(CrudRepository<>), typeof(ICrudRepository<>));

        //Services
        services.AddBaseClassArchitecture(typeof(CrudService<,>), typeof(ICrudService<>));

        //Helpers
        services.AddScoped<IFileHelper, FileHelper>();
        services.AddScoped<IColorHelper, ColorHelper>();
        services.AddScoped<IJwtTokenFactory, JwtTokenFactory>();
        services.AddScoped<ILinkFactory, LinkFactory>();
    }
}