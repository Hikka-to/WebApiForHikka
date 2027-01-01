using System.Reflection;
using Microsoft.EntityFrameworkCore.Metadata;
using WebApiForHikka.SharedFunction.Filtering.Transforms;

namespace WebApiForHikka.SharedFunction.Filtering;

public static partial class Filtering
{
    static Filtering()
    {
        Transforms =
        [
            ..Transforms,
            ..GetLoadableTypes(Assembly.GetExecutingAssembly()).Where(t =>
                    t is { IsClass: true, IsAbstract: false, IsGenericType: false } &&
                    t.GetConstructors().Any(c => c.GetParameters().Length == 0) &&
                    typeof(IFilteringTransform).IsAssignableFrom(t) && Transforms.All(t2 => t2.GetType() != t))
                .Select(Activator.CreateInstance).OfType<IFilteringTransform>()
        ];

        SortTransforms = Transforms.Where(IsSortTransform).ToArray();
        FilterTransforms = Transforms.Where(IsFilterTransform).ToArray();
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.OfType<Type>();
        }
    }

    public static bool IsSortTransform(IFilteringTransform transform)
    {
        return transform is ISortFilteringTransform or not IFilterFilteringTransform;
    }

    public static bool IsFilterTransform(IFilteringTransform transform)
    {
        return transform is IFilterFilteringTransform or not ISortFilteringTransform;
    }

    public static IEnumerable<IFilteringTransform> SortTransforms { get; }

    public static IEnumerable<IFilteringTransform> FilterTransforms { get; }

    public static string GetReadablePath(this IEnumerable<FilteringItem> items)
    {
        return string.Join(".", items.Select(i => i.ReadableName));
    }

    public static string GetActualPath(this IEnumerable<FilteringItem> items)
    {
        return string.Join(".", items.Select(i => i.ActualName));
    }

    public static FilteringItem GetPropertyInfo(this IEnumerable<FilteringItem> items)
    {
        return items.Last();
    }

    public static IPropertyBase GetProperty(this IEnumerable<FilteringItem> items)
    {
        return items.Last().Property;
    }
}