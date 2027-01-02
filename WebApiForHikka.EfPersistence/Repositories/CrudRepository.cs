using System.Collections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using WebApiForHikka.Application.Shared;
using WebApiForHikka.Constants.Shared;
using WebApiForHikka.Domain;
using WebApiForHikka.EfPersistence.Data;
using WebApiForHikka.EfPersistence.Extensions;
using WebApiForHikka.SharedFunction.Filtering;
using WebApiForHikka.Domain.Models;
using IModel = WebApiForHikka.Domain.Models.IModel;

namespace WebApiForHikka.EfPersistence.Repositories;

public abstract class CrudRepository<TModel>(HikkaDbContext dbContext) : ICrudRepository<TModel>
    where TModel : class, IModel
{
    protected readonly HikkaDbContext DbContext = dbContext;

    protected virtual IQueryable<TModel> ApplyIncludes(IQueryable<TModel> query)
    {
        if (typeof(IModelWithSeoAddition).IsAssignableFrom(typeof(TModel)))
            return query.Include(nameof(IModelWithSeoAddition.SeoAddition));

        return query;
    }

    public virtual async Task<Guid> AddAsync(TModel model, CancellationToken cancellationToken)
    {
        var modelEntry = DbContext.Entry(model);
        if (modelEntry.Properties.FirstOrDefault(p => p.Metadata.Name == "CreatedAt") is
            { } createdAtProperty)
            createdAtProperty.CurrentValue = DateTime.UtcNow;
        if (modelEntry.Properties.FirstOrDefault(p => p.Metadata.Name == "UpdatedAt") is
            { } updatedAtProperty)
            updatedAtProperty.CurrentValue = DateTime.UtcNow;

        await DbContext.Set<TModel>().AddAsync(model, cancellationToken);
        await DbContext.SaveChangesAsync(cancellationToken);
        return model.Id;
    }

    public virtual async Task UpdateAsync(TModel model, CancellationToken cancellationToken)
    {
        var entity = await DbContext.Set<TModel>()
            .FirstOrDefaultAsync(e => e.Id == model.Id, cancellationToken);
        if (entity is null)
            return;

        Update(model, entity);
        await DbContext.SaveChangesAsync(cancellationToken);
    }

    public virtual async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await DbContext.Set<TModel>()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (entity is null)
            return;

        DbContext.Set<TModel>().Remove(entity);
        await DbContext.SaveChangesAsync(cancellationToken);
    }

    public virtual async Task<TModel?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        return await ApplyIncludes(DbContext.Set<TModel>())
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public virtual async Task<PaginatedCollection<TModel>> GetAllAsync(FilterPagination dto,
        CancellationToken cancellationToken)
    {
        return await PaginateAsync(DbContext.Set<TModel>().AsNoTracking(), dto, cancellationToken);
    }

    protected async Task<PaginatedCollection<TModel>> PaginateAsync(
        IQueryable<TModel> query,
        FilterPagination dto,
        CancellationToken cancellationToken)
    {
        var pageNumber = Math.Max(dto.PageNumber, SharedNumberConstatnts.MinPageNumber);
        var pageSize = Math.Clamp(dto.PageSize, SharedNumberConstatnts.MinPageSize,
            SharedNumberConstatnts.MaxPageSize);
        var skipLong = (long)(pageNumber - 1) * pageSize;

        query = dto.Filters.Aggregate(query,
            (current, filter) => Filter(current, filter));
        var totalItems = await query.CountAsync(cancellationToken);

        var sorts = dto.Sorts as ICollection<Sort> ?? dto.Sorts.ToArray();
        query = sorts.Aggregate(query,
            (current, sort) => Sort(current, sort.Column, sort.SortOrder == SortOrder.Asc));

        if (sorts.Count == 0)
            query = typeof(IOrderedQueryable<TModel>).IsAssignableFrom(query.Expression.Type)
                ? ((IOrderedQueryable<TModel>)query).ThenBy(e => e.Id)
                : query.OrderBy(e => e.Id);

        if (skipLong >= totalItems)
            return new PaginatedCollection<TModel>([], totalItems);

        var models = await ApplyIncludes(query)
            .Skip((int)skipLong)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedCollection<TModel>(models, totalItems);
    }

    public virtual async Task<ICollection<TModel>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await ApplyIncludes(DbContext.Set<TModel>().AsNoTracking())
            .ToListAsync(cancellationToken);
    }

    public virtual async Task<ICollection<TModel?>> GetAllModelsByIdsAsync(List<Guid> ids,
        CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
            return [];

        return (await ApplyIncludes(DbContext.Set<TModel>())
            .Where(m => ids.Contains(m.Id))
            .ToListAsync(cancellationToken))!;
    }

    public virtual TModel? Get(Guid id)
    {
        return ApplyIncludes(DbContext.Set<TModel>()).FirstOrDefault(e => e.Id == id);
    }

    protected virtual void Update<TEntityModel, TUpdateModel>(TUpdateModel model,
        TEntityModel entity)
        where TEntityModel : TModel
        where TUpdateModel : TEntityModel
    {
        var entityEntry = DbContext.Entry(entity);
        if (!entityEntry.Metadata.ClrType.IsInstanceOfType(model))
            throw new InvalidOperationException("Model and entity must be of the same type");

        var modelEntry = DbContext.Entry(model);
        foreach (var property in entityEntry.Properties)
            if (!property.Metadata.IsPrimaryKey() &&
                !property.Metadata.IsShadowProperty() &&
                ((property.Metadata.PropertyInfo?.SetMethod?.IsPublic ?? false) ||
                 (property.Metadata.FieldInfo?.IsPublic ?? false)))
                switch (property.Metadata.Name)
                {
                    case "CreatedAt":
                        continue;
                    case "UpdatedAt":
                        property.CurrentValue = DateTime.UtcNow;
                        break;
                    default:
                        property.CurrentValue =
                            modelEntry.Property(property.Metadata.Name).CurrentValue;
                        break;
                }

        var entityClrType = entityEntry.Metadata.ClrType;
        foreach (var navigation in entityEntry.Navigations)
        {
            var modelNavigation = modelEntry.Navigation(navigation.Metadata.Name);
            if (navigation is CollectionEntry)
            {
                if (modelNavigation.CurrentValue is null)
                    continue;

                if (navigation.Metadata is ISkipNavigation &&
                    IsEmptyCollection(modelNavigation.CurrentValue))
                    continue;

                navigation.CurrentValue = modelNavigation.CurrentValue;
                continue;
            }

            var navigationMetadata = navigation.Metadata as INavigation;
            var foreignKey = navigationMetadata?.ForeignKey.Properties[0];
            var isDependentForeignKey =
                foreignKey != null &&
                foreignKey.DeclaringType.ClrType.IsAssignableFrom(entityClrType);
            var modelForeignKey = isDependentForeignKey
                ? modelEntry.CurrentValues[foreignKey!.Name]
                : null;
            var entityForeignKey = isDependentForeignKey
                ? entityEntry.CurrentValues[foreignKey!.Name]
                : null;
            switch (modelNavigation.CurrentValue)
            {
                case null when foreignKey is { IsNullable: false }:
                case null when modelForeignKey != null &&
                               !Equals(modelForeignKey, entityForeignKey):
                    continue;
                default:
                    navigation.CurrentValue = modelNavigation.CurrentValue;
                    break;
            }
        }
    }

    private static bool IsEmptyCollection(object value)
    {
        if (value is ICollection collection)
            return collection.Count == 0;

        if (value is not IEnumerable enumerable)
            return false;

        var enumerator = enumerable.GetEnumerator();
        try
        {
            return !enumerator.MoveNext();
        }
        finally
        {
            (enumerator as IDisposable)?.Dispose();
        }
    }

    protected virtual IQueryable<TModel> Filter(IQueryable<TModel> query,
        IEnumerable<Filter> filters)
    {
        var entityType = DbContext.Model.FindEntityType(typeof(TModel)) ??
                         throw new InvalidOperationException(
                             $"Entity type for {typeof(TModel)} not found.");

        filters = filters.ToArray();
        var errors = filters
            .Where(filter =>
                !FilterColumnSelector.TryGetColumnByReadablePath(entityType, filter.Column, out var column) ||
                !FilterColumnSelector.GetFilterTypes(column.GetProperty().ClrType)
                    .Contains(filter.FilterType))
            .Select(filter => filter.Column)
            .ToArray();

        if (errors.Length != 0)
            throw new InvalidOperationException(
                $"Columns [{string.Join(", ", errors)}] are not valid for {typeof(TModel)} filter");

        var actualFilters = filters.Select(filter => filter with
        {
            Column = FilterColumnSelector.GetColumnByReadablePath(entityType, filter.Column)
                .GetActualPath()
        });

        return query.Filter(actualFilters);
    }

    protected virtual IOrderedQueryable<TModel> Sort(IQueryable<TModel> query, string orderBy,
        bool isAscending)
    {
        if (typeof(IOrderedQueryable<TModel>).IsAssignableFrom(query.Expression.Type))
            return ThenSort((IOrderedQueryable<TModel>)query, orderBy, isAscending);

        var entityType = DbContext.Model.FindEntityType(typeof(TModel)) ??
                         throw new InvalidOperationException(
                             $"Entity type for {typeof(TModel)} not found.");

        if (SortColumnSelector.TryGetColumnByReadablePath(entityType, orderBy, out var column))
            return query.Sort(column.GetActualPath(), isAscending);

        throw new InvalidOperationException(
            $"Column {orderBy} is not valid for {typeof(TModel)} sort");
    }

    protected virtual IOrderedQueryable<TModel> ThenSort(IOrderedQueryable<TModel> query,
        string orderBy,
        bool isAscending)
    {
        var entityType = DbContext.Model.FindEntityType(typeof(TModel)) ??
                         throw new InvalidOperationException(
                             $"Entity type for {typeof(TModel)} not found.");

        if (SortColumnSelector.TryGetColumnByReadablePath(entityType, orderBy, out var column))
            return query.ThenSort(column.GetActualPath(), isAscending);

        throw new InvalidOperationException(
            $"Column {orderBy} is not valid for {typeof(TModel)} sort");
    }
}