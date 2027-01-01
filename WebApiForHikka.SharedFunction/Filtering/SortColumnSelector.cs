using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace WebApiForHikka.SharedFunction.Filtering;

public class SortColumnSelector
{
    private sealed record CachedEntityColumns(
        FilteringItem[][] Columns,
        IReadOnlyDictionary<string, FilteringItem[]> ByReadablePath,
        IReadOnlyDictionary<string, FilteringItem[]> ByActualPath);

    private static readonly ConcurrentDictionary<IEntityType, CachedEntityColumns> ColumnCache = new();

    private static bool IsSummableForCollectionSort(IPropertyBase property)
    {
        if (property is INavigationBase { IsCollection: true })
            return true;

        var clrType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
        return clrType == typeof(bool) ||
               clrType == typeof(int) ||
               clrType == typeof(long) ||
               clrType == typeof(float) ||
               clrType == typeof(double) ||
               clrType == typeof(decimal);
    }

    private static List<FilteringItem[]> GetNavigationColumns(
        IEntityType entityType)
    {
        List<FilteringItem[]> columns = [];
        INavigationBase[] navigations =
        [
            ..entityType.GetNavigations(),
            ..entityType.GetSkipNavigations()
        ];

        columns.AddRange(from navigation in navigations
            where navigation.IsCollection &&
                  ((navigation.FieldInfo?.IsPublic ?? false) ||
                   (navigation.PropertyInfo?.GetMethod?.IsPublic ?? false))
            select (FilteringItem[]) [new FilteringItem(navigation.Name, navigation.Name, navigation)]);

        columns.AddRange(from property in entityType.GetProperties()
            where (property.FieldInfo?.IsPublic ?? false) || (property.PropertyInfo?.GetMethod?.IsPublic ?? false)
            select (FilteringItem[]) [new FilteringItem(property.GetColumnName(), property.Name, property)]);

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

        foreach (var navigation in navigations)
        {
            var targetEntityType = navigation.TargetEntityType;
            if ((!navigation.FieldInfo?.IsPublic ?? true) &&
                (navigation.PropertyInfo?.GetMethod == null || !navigation.PropertyInfo.GetMethod.IsPublic)) continue;
            var targetColumns = GetNavigationColumns(targetEntityType);
            var filteringItem = new FilteringItem(navigation.Name, navigation.Name, navigation);

            columns.AddRange(targetColumns
                .Where(c => !navigation.IsCollection || IsSummableForCollectionSort(c.GetProperty()))
                .Select(targetColumn => (FilteringItem[]) [filteringItem, ..targetColumn]));
            if (navigation.IsCollection) columns.Add([filteringItem]);
        }

        columns.AddRange(entityType.GetProperties()
            .Where(p => (p.FieldInfo?.IsPublic ?? false) || (p.PropertyInfo?.GetMethod?.IsPublic ?? false))
            .Select(property => (FilteringItem[])
                [new FilteringItem(property.GetColumnName(), property.Name, property)]));

        columns.Reverse();

        var transformed = Filtering.SortTransforms
            .Aggregate(columns as IEnumerable<IEnumerable<FilteringItem>>,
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

    public static IEnumerable<IEnumerable<FilteringItem>> GetColumns(
        IEntityType entityType)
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

    public static IEnumerable<FilteringItem> GetColumnsByReadablePath(IEntityType entityType, string readablePath)
    {
        if (GetCachedColumns(entityType).ByReadablePath.TryGetValue(readablePath, out var cachedColumn))
            return cachedColumn;

        throw new InvalidOperationException("Sequence contains no matching element");
    }

    public static IEnumerable<FilteringItem> GetColumnsByActualPath(IEntityType entityType, string actualPath)
    {
        if (GetCachedColumns(entityType).ByActualPath.TryGetValue(actualPath, out var cachedColumn))
            return cachedColumn;

        throw new InvalidOperationException("Sequence contains no matching element");
    }
}