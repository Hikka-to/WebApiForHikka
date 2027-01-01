using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using NpgsqlTypes;
using WebApiForHikka.Domain;

namespace WebApiForHikka.SharedFunction.Filtering;

public class FilterColumnSelector
{
    private sealed record CachedEntityColumns(
        FilteringItem[][] Columns,
        IReadOnlyDictionary<string, FilteringItem[]> ByReadablePath,
        IReadOnlyDictionary<string, FilteringItem[]> ByActualPath);

    private static readonly ConcurrentDictionary<IEntityType, CachedEntityColumns> ColumnCache = new();

    private static readonly FilterType[] TsVectorFilterTypes =
    [
        FilterType.WebSearch,
        FilterType.OrderedWebSearch,
        FilterType.DescendingOrderedWebSearch
    ];

    private static readonly FilterType[] StringFilterTypes =
    [
        FilterType.Strict,
        FilterType.Like,
        FilterType.InsensitiveLike,
        FilterType.Contains,
        FilterType.InsensitiveContains,
        FilterType.StartsWith,
        FilterType.EndsWith,
        FilterType.InsensitiveStartsWith,
        FilterType.InsensitiveEndsWith,
        FilterType.Bigger,
        FilterType.Smaller,
        FilterType.BiggerOrEqual,
        FilterType.SmallerOrEqual,
        FilterType.WebSearch,
        FilterType.OrderedWebSearch,
        FilterType.DescendingOrderedWebSearch
    ];

    private static readonly FilterType[] StringCollectionFilterTypes =
    [
        FilterType.Strict,
        FilterType.Like,
        FilterType.InsensitiveLike,
        FilterType.Contains,
        FilterType.InsensitiveContains,
        FilterType.StartsWith,
        FilterType.EndsWith,
        FilterType.InsensitiveStartsWith,
        FilterType.InsensitiveEndsWith,
        FilterType.WebSearch,
        FilterType.OrderedWebSearch,
        FilterType.DescendingOrderedWebSearch
    ];

    private static readonly FilterType[] ComparableFilterTypes =
    [
        FilterType.Strict,
        FilterType.Bigger,
        FilterType.Smaller,
        FilterType.BiggerOrEqual,
        FilterType.SmallerOrEqual
    ];

    private static readonly FilterType[] StrictOnlyFilterTypes =
    [
        FilterType.Strict
    ];

    private static List<FilteringItem[]> GetNavigationColumns(IEntityType entityType)
    {
        List<FilteringItem[]> columns = [];
        columns.AddRange(entityType.GetProperties()
            .Where(p =>
                (p.FieldInfo?.IsPublic ?? false) || (p.PropertyInfo?.GetMethod?.IsPublic ?? false))
            .Select(property => (FilteringItem[])
                [new FilteringItem(property.GetColumnName(), property.Name, property)]));

        return columns;
    }

    private static CachedEntityColumns BuildColumns(IEntityType entityType)
    {
        List<FilteringItem[]> columns = [];
        INavigationBase[] navigations =
        [
            ..entityType.GetNavigations(),
            ..entityType.GetSkipNavigations()
        ];

        columns.AddRange(from navigation in navigations
            let targetEntityType = navigation.TargetEntityType
            where (navigation.FieldInfo?.IsPublic ?? false) ||
                  (navigation.PropertyInfo?.GetMethod?.IsPublic ?? false)
            let targetColumns = GetNavigationColumns(targetEntityType)
            from targetColumn in targetColumns
            select (FilteringItem[])
                [new FilteringItem(navigation.Name, navigation.Name, navigation), ..targetColumn]);

        columns.AddRange(entityType.GetProperties()
            .Where(p =>
                (p.FieldInfo?.IsPublic ?? false) || (p.PropertyInfo?.GetMethod?.IsPublic ?? false))
            .Select(property => (FilteringItem[])
                [new FilteringItem(property.GetColumnName(), property.Name, property)]));

        columns.Reverse();

        var transformed = Filtering.FilterTransforms
            .Aggregate(
                columns as IEnumerable<IEnumerable<FilteringItem>>,
                (current, transform) => transform.Transform(entityType, current))
            .Select(c => c as FilteringItem[] ?? c.ToArray())
            .ToArray();

        var byReadablePath = new Dictionary<string, FilteringItem[]>(transformed.Length);
        var byActualPath = new Dictionary<string, FilteringItem[]>(transformed.Length);

        foreach (var column in transformed)
        {
            byReadablePath.TryAdd(column.GetReadablePath(), column);
            byActualPath.TryAdd(column.GetActualPath(), column);
        }

        return new CachedEntityColumns(transformed, byReadablePath, byActualPath);
    }

    private static CachedEntityColumns GetCachedColumns(IEntityType entityType)
    {
        return ColumnCache.GetOrAdd(entityType, BuildColumns);
    }

    public static IEnumerable<IEnumerable<FilteringItem>> GetColumns(IEntityType entityType)
    {
        return GetCachedColumns(entityType).Columns;
    }

    public static bool IsColumnValidByReadablePath(IEntityType entityType, string readablePath)
    {
        return GetCachedColumns(entityType).ByReadablePath.ContainsKey(readablePath);
    }

    public static bool IsColumnValidByActualPath(IEntityType entityType, string actualPath)
    {
        return GetCachedColumns(entityType).ByActualPath.ContainsKey(actualPath);
    }

    public static bool TryGetColumnByReadablePath(IEntityType entityType, string readablePath,
        [NotNullWhen(true)] out IEnumerable<FilteringItem>? column)
    {
        if (GetCachedColumns(entityType).ByReadablePath.TryGetValue(readablePath, out var cachedColumn))
        {
            column = cachedColumn;
            return true;
        }

        column = null;
        return false;
    }

    public static bool TryGetColumnByActualPath(IEntityType entityType, string actualPath,
        [NotNullWhen(true)] out IEnumerable<FilteringItem>? column)
    {
        if (GetCachedColumns(entityType).ByActualPath.TryGetValue(actualPath, out var cachedColumn))
        {
            column = cachedColumn;
            return true;
        }

        column = null;
        return false;
    }

    public static IEnumerable<FilteringItem> GetColumnByReadablePath(IEntityType entityType,
        string readablePath)
    {
        if (GetCachedColumns(entityType).ByReadablePath.TryGetValue(readablePath, out var cachedColumn))
            return cachedColumn;

        throw new InvalidOperationException("Sequence contains no matching element");
    }

    public static IEnumerable<FilteringItem> GetColumnByActualPath(IEntityType entityType,
        string actualPath)
    {
        if (GetCachedColumns(entityType).ByActualPath.TryGetValue(actualPath, out var cachedColumn))
            return cachedColumn;

        throw new InvalidOperationException("Sequence contains no matching element");
    }

    private static bool IsStringCollection(Type type)
    {
        if (type == typeof(string))
            return false;

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            return type.GetGenericArguments()[0] == typeof(string);

        return type.GetInterfaces().Any(i =>
            i.IsGenericType &&
            i.GetGenericTypeDefinition() == typeof(IEnumerable<>) &&
            i.GetGenericArguments()[0] == typeof(string));
    }

    public static IEnumerable<FilterType> GetFilterTypes(Type type)
    {
        if (typeof(NpgsqlTsVector).IsAssignableFrom(type))
            return TsVectorFilterTypes;

        if (type == typeof(string))
            return StringFilterTypes;

        if (IsStringCollection(type))
            return StringCollectionFilterTypes;

        var underlyingType = Nullable.GetUnderlyingType(type) ?? type;
        if (typeof(IComparable).IsAssignableFrom(underlyingType))
            return ComparableFilterTypes;

        return StrictOnlyFilterTypes;
    }
}