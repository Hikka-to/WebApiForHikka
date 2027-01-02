namespace WebApiForHikka.WebApi.Helpers;

public interface IHikkaMapper
{
    TDestination Map<TDestination>(object? source);
}
