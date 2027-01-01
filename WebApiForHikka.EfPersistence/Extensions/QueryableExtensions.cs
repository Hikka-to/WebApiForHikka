using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;
using WebApiForHikka.Domain;

namespace WebApiForHikka.EfPersistence.Extensions;

internal static class QueryableExtensions
{
    private sealed class ValueHolder<T>(T value)
    {
        public T Value { get; } = value;
    }

    private static Expression CreateParameterExpression<T>(T value)
    {
        return Expression.Property(
            Expression.Constant(new ValueHolder<T>(value)),
            nameof(ValueHolder<T>.Value));
    }

    private static Expression CreateParameterExpression(object value, Type type)
    {
        var holderType = typeof(ValueHolder<>).MakeGenericType(type);
        var holder = Activator.CreateInstance(holderType, value)!;
        return Expression.Property(
            Expression.Constant(holder, holderType),
            nameof(ValueHolder<object>.Value));
    }

    private static string EscapeLikePattern(string filter)
    {
        return filter
            .Replace(@"\", @"\\")
            .Replace("%", @"\%")
            .Replace("_", @"\_")
            .Replace("[", @"\[");
    }

    private static Expression CreateCompareToExpression(Expression body, string filter)
    {
        var targetType = Nullable.GetUnderlyingType(body.Type) ?? body.Type;
        var parsedFilter = ToType(targetType, filter);
        var parameterExpression = CreateParameterExpression(parsedFilter, targetType);

        var compareTo = body.Type.GetMethod("CompareTo", [targetType]) ??
                        body.Type.GetMethod("CompareTo", [typeof(object)]);

        if (compareTo is null)
            throw new ArgumentException($"Type '{body.Type.Name}' does not support comparison.",
                nameof(body));

        var expectedParamType = compareTo.GetParameters()[0].ParameterType;
        if (parameterExpression.Type != expectedParamType)
            parameterExpression = Expression.Convert(parameterExpression, expectedParamType);

        return Expression.Call(body, compareTo, parameterExpression);
    }

    private static readonly ReadOnlyDictionary<FilterType, Func<Expression, string, Expression>>
        Filters =
            new Dictionary<FilterType, Func<Expression, string, Expression>>
            {
                [FilterType.Strict] = (body, filter) =>
                {
                    if (body.Type == typeof(string))
                        return Expression.Equal(body, CreateParameterExpression(filter));

                    if (TryToType(body.Type, filter, out var parsedFilter))
                    {
                        var targetType = Nullable.GetUnderlyingType(body.Type) ?? body.Type;
                        var parameterExpression = CreateParameterExpression(parsedFilter!, targetType);
                        if (body.Type != targetType)
                            parameterExpression = Expression.Convert(parameterExpression, body.Type);
                        return Expression.Equal(body, parameterExpression);
                    }

                    body = Expression.Call(body, "ToString", Type.EmptyTypes);
                    return Expression.Equal(body, CreateParameterExpression(filter));
                },
                [FilterType.Like] = (body, filter) =>
                {
                    if (body.Type != typeof(string))
                        body = Expression.Call(body, "ToString", Type.EmptyTypes);
                    return Expression.Call(typeof(DbFunctionsExtensions), "Like", Type.EmptyTypes,
                        Expression.Constant(EF.Functions), body,
                        CreateParameterExpression(filter));
                },
                [FilterType.InsensitiveLike] = (body, filter) =>
                {
                    if (body.Type != typeof(string))
                        body = Expression.Call(body, "ToString", Type.EmptyTypes);
                    return Expression.Call(typeof(NpgsqlDbFunctionsExtensions), "ILike",
                        Type.EmptyTypes,
                        Expression.Constant(EF.Functions), body,
                        CreateParameterExpression(filter));
                },
                [FilterType.Contains] = (body, filter) =>
                {
                    if (body.Type != typeof(string))
                        body = Expression.Call(body, "ToString", Type.EmptyTypes);
                    var escaped = EscapeLikePattern(filter);
                    return Expression.Call(typeof(DbFunctionsExtensions), "Like", Type.EmptyTypes,
                        Expression.Constant(EF.Functions), body,
                        CreateParameterExpression($"%{escaped}%"),
                        Expression.Constant("\\"));
                },
                [FilterType.InsensitiveContains] = (body, filter) =>
                {
                    if (body.Type != typeof(string))
                        body = Expression.Call(body, "ToString", Type.EmptyTypes);
                    var escaped = EscapeLikePattern(filter);
                    return Expression.Call(typeof(NpgsqlDbFunctionsExtensions), "ILike",
                        Type.EmptyTypes,
                        Expression.Constant(EF.Functions), body,
                        CreateParameterExpression($"%{escaped}%"),
                        Expression.Constant("\\"));
                },
                [FilterType.StartsWith] = (body, filter) =>
                {
                    if (body.Type != typeof(string))
                        body = Expression.Call(body, "ToString", Type.EmptyTypes);
                    return Expression.Call(body, "StartsWith", Type.EmptyTypes,
                        CreateParameterExpression(filter));
                },
                [FilterType.EndsWith] = (body, filter) =>
                {
                    if (body.Type != typeof(string))
                        body = Expression.Call(body, "ToString", Type.EmptyTypes);
                    return Expression.Call(body, "EndsWith", Type.EmptyTypes,
                        CreateParameterExpression(filter));
                },
                [FilterType.InsensitiveStartsWith] = (body, filter) =>
                {
                    if (body.Type != typeof(string))
                        body = Expression.Call(body, "ToString", Type.EmptyTypes);
                    var escaped = EscapeLikePattern(filter);
                    return Expression.Call(typeof(NpgsqlDbFunctionsExtensions), "ILike",
                        Type.EmptyTypes,
                        Expression.Constant(EF.Functions), body,
                        CreateParameterExpression($"{escaped}%"),
                        Expression.Constant("\\"));
                },
                [FilterType.InsensitiveEndsWith] = (body, filter) =>
                {
                    if (body.Type != typeof(string))
                        body = Expression.Call(body, "ToString", Type.EmptyTypes);
                    var escaped = EscapeLikePattern(filter);
                    return Expression.Call(typeof(NpgsqlDbFunctionsExtensions), "ILike",
                        Type.EmptyTypes,
                        Expression.Constant(EF.Functions), body,
                        CreateParameterExpression($"%{escaped}"),
                        Expression.Constant("\\"));
                },
                [FilterType.Bigger] = (body, filter) =>
                {
                    var compare = CreateCompareToExpression(body, filter);
                    return Expression.GreaterThan(compare, Expression.Constant(0));
                },
                [FilterType.Smaller] = (body, filter) =>
                {
                    var compare = CreateCompareToExpression(body, filter);
                    return Expression.LessThan(compare, Expression.Constant(0));
                },
                [FilterType.BiggerOrEqual] = (body, filter) =>
                {
                    var compare = CreateCompareToExpression(body, filter);
                    return Expression.GreaterThanOrEqual(compare, Expression.Constant(0));
                },
                [FilterType.SmallerOrEqual] = (body, filter) =>
                {
                    var compare = CreateCompareToExpression(body, filter);
                    return Expression.LessThanOrEqual(compare, Expression.Constant(0));
                },
                [FilterType.WebSearch] = (body, filter) =>
                {
                    if (body.Type != typeof(NpgsqlTsVector) && body.Type != typeof(string))
                        body = Expression.Call(body, "ToString", Type.EmptyTypes);
                    if (body.Type != typeof(NpgsqlTsVector))
                        body = Expression.Call(typeof(NpgsqlFullTextSearchDbFunctionsExtensions),
                            "ToTsVector", Type.EmptyTypes, Expression.Constant(EF.Functions), body);

                    var query =
                        Expression.Call(typeof(NpgsqlFullTextSearchDbFunctionsExtensions),
                            "WebSearchToTsQuery", Type.EmptyTypes,
                            Expression.Constant(EF.Functions),
                            CreateParameterExpression(filter));
                    return Expression.Call(typeof(NpgsqlFullTextSearchLinqExtensions), "Matches",
                        Type.EmptyTypes, body, query);
                }
            }.AsReadOnly();

    private static bool TryToType(Type type, string filter, out object? value)
    {
        try
        {
            value = ToType(type, filter);
            return true;
        }
        catch (ArgumentException)
        {
            value = null;
            return false;
        }
    }

    private static object ToType(Type type, string filter)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        if (type == typeof(string))
            return filter;

        if (type.IsEnum)
        {
            if (Enum.TryParse(type, filter, ignoreCase: true, out var enumValue) &&
                Enum.IsDefined(type, enumValue))
                return enumValue;

            throw new ArgumentException(
                $"Value '{filter}' is not valid for enum type '{type.Name}'.", nameof(filter));
        }

        if (type == typeof(DateTime))
        {
            if (DateTime.TryParse(filter, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                    out var dateTime))
                return DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);

            throw new ArgumentException(
                $"Value '{filter}' is not a valid DateTime.", nameof(filter));
        }

        if (type.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, null,
                [typeof(string), typeof(IFormatProvider)], null) is { } cultureParseMethod)
        {
            try
            {
                return cultureParseMethod.Invoke(null, [filter, CultureInfo.InvariantCulture])!;
            }
            catch (TargetInvocationException ex)
            {
                throw new ArgumentException(
                    $"Value '{filter}' could not be parsed as '{type.Name}'.",
                    nameof(filter), ex.InnerException ?? ex);
            }
        }

        if (type.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, null,
                [typeof(string)], null) is { } parseMethod)
        {
            try
            {
                return parseMethod.Invoke(null, [filter])!;
            }
            catch (TargetInvocationException ex)
            {
                throw new ArgumentException(
                    $"Value '{filter}' could not be parsed as '{type.Name}'.",
                    nameof(filter), ex.InnerException ?? ex);
            }
        }

        if (type.GetConstructor([typeof(string)]) is { } constructor)
        {
            try
            {
                return constructor.Invoke([filter]);
            }
            catch (TargetInvocationException ex)
            {
                throw new ArgumentException(
                    $"Value '{filter}' could not be parsed as '{type.Name}'.",
                    nameof(filter), ex.InnerException ?? ex);
            }
        }

        throw new ArgumentException($"Type '{type.Name}' is not supported.", nameof(type));
    }

    private static bool IsNullableType(this Type type, string propertyOrField)
    {
        var nullabilityContext = new NullabilityInfoContext();
        if (type.GetProperty(propertyOrField) is { } propertyInfo)
        {
            if (Nullable.GetUnderlyingType(propertyInfo.PropertyType) is not null)
                return true;

            var nullabilityInfo = nullabilityContext.Create(propertyInfo);
            return nullabilityInfo.ReadState is NullabilityState.Nullable;
        }

        if (type.GetField(propertyOrField) is not { } fieldInfo) return false;
        {
            if (Nullable.GetUnderlyingType(fieldInfo.FieldType) is not null)
                return true;

            var nullabilityInfo = nullabilityContext.Create(fieldInfo);
            return nullabilityInfo.ReadState is NullabilityState.Nullable;
        }
    }

    private static string GetParameterName(int index)
    {
        return $"p{index}";
    }

    private static Expression NullConditional(this Expression expression, Expression body,
        string propertyOrField)
    {
        var property = Expression.PropertyOrField(expression, propertyOrField);
        var canBeNull = !property.Type.IsValueType ||
                        Nullable.GetUnderlyingType(property.Type) is not null;

        return canBeNull && expression.Type.IsNullableType(propertyOrField)
            ? Expression.Condition(
                Expression.NotEqual(property, Expression.Constant(null, property.Type)),
                body,
                Expression.Default(body.Type))
            : body;
    }

    private static Expression GetFilterBody(Expression body, string[] properties, Filter filter,
        int paramIndex = 0)
    {
        if (body.Type != typeof(string) && body.Type.GetInterfaces()
                    .FirstOrDefault(i =>
                        i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>)) is
                { } enumerableType)
        {
            var enumArgType = enumerableType.GetGenericArguments()[0];
            var param = Expression.Parameter(enumArgType, GetParameterName(paramIndex + 1));
            Expression anyBody = param;
            anyBody = GetFilterBody(anyBody, properties, filter, paramIndex + 1);

            var anyLambda = Expression.Lambda(anyBody, param);
            var anyCall = Expression.Call(
                typeof(IQueryable).IsAssignableFrom(body.Type)
                    ? typeof(Queryable)
                    : typeof(Enumerable), "Any",
                [enumArgType], body, anyLambda);
            return anyCall;
        }

        if (properties.Length != 0)
        {
            var property = Expression.PropertyOrField(body, properties[0]);

            if (Nullable.GetUnderlyingType(property.Type) is not null)
                property = Expression.Property(property, "Value");

            return body.NullConditional(
                GetFilterBody(property,
                    properties[1..],
                    filter,
                    paramIndex + 1),
                properties[0]);
        }

        var filterType = filter.FilterType is
            FilterType.OrderedWebSearch or FilterType.DescendingOrderedWebSearch
            ? FilterType.WebSearch
            : filter.FilterType;

        body = Filters[filterType](body, filter.SearchTerm);

        if (filter.Negate)
            body = Expression.Not(body);

        return body;
    }

    private static Expression GetSortBody(Expression body, string[] properties, int paramIndex = 0)
    {
        if (body.Type != typeof(string) && body.Type.GetInterfaces()
                    .FirstOrDefault(i =>
                        i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>)) is
                { } enumerableType)
        {
            var enumArgType = enumerableType.GetGenericArguments()[0];
            if (properties.Length == 0)
                return Expression.Call(
                    typeof(IQueryable).IsAssignableFrom(body.Type)
                        ? typeof(Queryable)
                        : typeof(Enumerable),
                    "Count", [enumArgType], body);

            var param = Expression.Parameter(enumArgType, GetParameterName(paramIndex + 1));
            Expression sumBody = param;
            sumBody = GetSortBody(sumBody, properties, paramIndex + 1);
            var sumLambda = Expression.Lambda(sumBody, param);
            var sumCall = Expression.Call(
                typeof(IQueryable).IsAssignableFrom(body.Type)
                    ? typeof(Queryable)
                    : typeof(Enumerable),
                "Sum", [enumArgType], body, sumLambda);
            return sumCall;
        }

        if (properties.Length == 0)
            return typeof(bool).IsAssignableFrom(body.Type)
                ? Expression.Condition(body, Expression.Constant(1), Expression.Constant(0))
                : body;

        var property = Expression.PropertyOrField(body, properties[0]);

        if (Nullable.GetUnderlyingType(property.Type) is not null)
            property = Expression.Property(property, "Value");

        return body.NullConditional(
            GetSortBody(property, properties[1..], paramIndex + 1),
            properties[0]);
    }

    private static Expression GetRankSortBody(Expression body, string[] properties, string filter,
        int paramIndex = 0)
    {
        if (body.Type != typeof(string) && body.Type.GetInterfaces()
                    .FirstOrDefault(i =>
                        i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>)) is
                { } enumerableType)
        {
            var enumArgType = enumerableType.GetGenericArguments()[0];
            var param = Expression.Parameter(enumArgType, GetParameterName(paramIndex + 1));
            Expression maxBody = param;
            maxBody = GetRankSortBody(maxBody, properties, filter, paramIndex + 1);

            var maxLambda = Expression.Lambda(maxBody, param);
            var maxCall = Expression.Call(
                typeof(IQueryable).IsAssignableFrom(body.Type)
                    ? typeof(Queryable)
                    : typeof(Enumerable), "Max",
                [enumArgType], body, maxLambda);
            return maxCall;
        }

        if (properties.Length != 0)
        {
            var property = Expression.PropertyOrField(body, properties[0]);

            if (Nullable.GetUnderlyingType(property.Type) is not null)
                property = Expression.Property(property, "Value");

            return body.NullConditional(
                GetRankSortBody(property,
                    properties[1..],
                    filter,
                    paramIndex + 1),
                properties[0]);
        }

        if (body.Type != typeof(NpgsqlTsVector) && body.Type != typeof(string))
            body = Expression.Call(body, "ToString", Type.EmptyTypes);
        if (body.Type != typeof(NpgsqlTsVector))
            body = Expression.Call(typeof(NpgsqlFullTextSearchDbFunctionsExtensions),
                "ToTsVector", Type.EmptyTypes, Expression.Constant(EF.Functions), body);

        var query =
            Expression.Call(typeof(NpgsqlFullTextSearchDbFunctionsExtensions),
                "WebSearchToTsQuery", Type.EmptyTypes,
                Expression.Constant(EF.Functions),
                CreateParameterExpression(filter));
        return Expression.Call(typeof(NpgsqlFullTextSearchLinqExtensions), "Rank",
            Type.EmptyTypes, body, query);
    }

    private static IOrderedQueryable<T> RankSort<T>(this IQueryable<T> source, string propertyName,
        string filter,
        bool isAscending = true)
    {
        var param = Expression.Parameter(typeof(T), "e");
        Expression body = param;
        body = GetRankSortBody(body, propertyName.Split('.'), filter);

        var lambda = Expression.Lambda(body, param);

        var queryExpr = isAscending
            ? Expression.Call(typeof(Queryable), "OrderBy", [typeof(T), body.Type],
                source.Expression, lambda)
            : Expression.Call(typeof(Queryable), "OrderByDescending", [typeof(T), body.Type],
                source.Expression,
                lambda);

        return (IOrderedQueryable<T>)source.Provider.CreateQuery<T>(queryExpr);
    }

    private static IOrderedQueryable<T> ThenRankSort<T>(this IOrderedQueryable<T> source,
        string propertyName, string filter,
        bool isAscending = true)
    {
        var param = Expression.Parameter(typeof(T), "e");
        Expression body = param;
        body = GetRankSortBody(body, propertyName.Split('.'), filter);

        var lambda = Expression.Lambda(body, param);

        var queryExpr = isAscending
            ? Expression.Call(typeof(Queryable), "ThenBy", [typeof(T), body.Type],
                source.Expression, lambda)
            : Expression.Call(typeof(Queryable), "ThenByDescending", [typeof(T), body.Type],
                source.Expression,
                lambda);

        return (IOrderedQueryable<T>)source.Provider.CreateQuery<T>(queryExpr);
    }

    public static IQueryable<T> Filter<T>(this IQueryable<T> source, Filter filter)
    {
        return source.Filter([filter]);
    }

    public static IQueryable<T> Filter<T>(this IQueryable<T> source, IEnumerable<Filter> filters)
    {
        var filterArray = filters as Filter[] ?? filters.ToArray();
        if (filterArray.Length == 0)
            return source;

        var param = Expression.Parameter(typeof(T), GetParameterName(0));
        var body = filterArray
            .Select(f => GetFilterBody(param, f.Column.Split('.'), f))
            .Aggregate<Expression>(Expression.OrElse);

        var lambda = Expression.Lambda<Func<T, bool>>(body, param);

        var query = source.Where(lambda);

        foreach (var filter in filterArray)
        {
            if (filter.FilterType is not (FilterType.OrderedWebSearch or FilterType.DescendingOrderedWebSearch))
                continue;

            var isAscending = filter.FilterType == FilterType.OrderedWebSearch;
            query = typeof(IOrderedQueryable<T>).IsAssignableFrom(query.Expression.Type)
                ? ((IOrderedQueryable<T>)query).ThenRankSort(filter.Column, filter.SearchTerm, isAscending)
                : query.RankSort(filter.Column, filter.SearchTerm, isAscending);
        }

        return query;
    }

    public static IOrderedQueryable<T> Sort<T>(this IQueryable<T> source, string propertyName,
        bool isAscending = true)
    {
        var param = Expression.Parameter(typeof(T), "e");
        Expression body = param;
        body = GetSortBody(body, propertyName.Split('.'));

        var lambda = Expression.Lambda(body, param);

        var queryExpr = isAscending
            ? Expression.Call(typeof(Queryable), "OrderBy", [typeof(T), body.Type],
                source.Expression, lambda)
            : Expression.Call(typeof(Queryable), "OrderByDescending", [typeof(T), body.Type],
                source.Expression,
                lambda);

        return (IOrderedQueryable<T>)source.Provider.CreateQuery<T>(queryExpr);
    }

    public static IOrderedQueryable<T> ThenSort<T>(this IOrderedQueryable<T> source,
        string propertyName,
        bool isAscending = true)
    {
        var param = Expression.Parameter(typeof(T), "e");
        Expression body = param;
        body = GetSortBody(body, propertyName.Split('.'));

        var lambda = Expression.Lambda(body, param);

        var queryExpr = isAscending
            ? Expression.Call(typeof(Queryable), "ThenBy", [typeof(T), body.Type],
                source.Expression, lambda)
            : Expression.Call(typeof(Queryable), "ThenByDescending", [typeof(T), body.Type],
                source.Expression,
                lambda);

        return (IOrderedQueryable<T>)source.Provider.CreateQuery<T>(queryExpr);
    }
}
