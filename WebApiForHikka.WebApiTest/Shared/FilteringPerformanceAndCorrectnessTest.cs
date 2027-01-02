using System.Linq.Expressions;
using System.Reflection;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using NpgsqlTypes;
using WebApiForHikka.Domain;
using WebApiForHikka.Domain.Models;
using WebApiForHikka.EfPersistence.Extensions;
using WebApiForHikka.SharedFunction.Extensions;
using WebApiForHikka.SharedFunction.Filtering;
using WebApiForHikka.SharedFunction.Filtering.Transforms;

namespace WebApiForHikka.Test.Shared;

public class FilteringPerformanceAndCorrectnessTest : SharedTest
{
    #region Test Models & Helpers

    private sealed class GeneralTransform : IFilteringTransform
    {
        public IEnumerable<IEnumerable<FilteringItem>> Transform(IEntityType entityType,
            IEnumerable<IEnumerable<FilteringItem>> items) => items;
    }

    private sealed class FilterOnlyTransform : IFilterFilteringTransform
    {
        public IEnumerable<IEnumerable<FilteringItem>> Transform(IEntityType entityType,
            IEnumerable<IEnumerable<FilteringItem>> items) => items;
    }

    private sealed class SortOnlyTransform : ISortFilteringTransform
    {
        public IEnumerable<IEnumerable<FilteringItem>> Transform(IEntityType entityType,
            IEnumerable<IEnumerable<FilteringItem>> items) => items;
    }

    private sealed class DualTransform : IFilterFilteringTransform, ISortFilteringTransform
    {
        public IEnumerable<IEnumerable<FilteringItem>> Transform(IEntityType entityType,
            IEnumerable<IEnumerable<FilteringItem>> items) => items;
    }

    private sealed class SortParentEntity
    {
        public int Id { get; set; }
        public List<SortChildEntity> Children { get; set; } = [];
    }

    private sealed class SortChildEntity
    {
        public int Id { get; set; }
        public int ParentId { get; set; }
        public float Rating { get; set; }
        public float? NullableRating { get; set; }
        public int? NullableCount { get; set; }
        public List<int> Scores { get; set; } = [];
        public List<SortGrandChildEntity> PublicGrandChildren { get; set; } = [];
        internal List<SortGrandChildEntity> InternalGrandChildren { get; set; } = [];
    }

    private sealed class SortGrandChildEntity
    {
        public int Id { get; set; }
    }

    private sealed class SortSelectorTestDbContext(DbContextOptions<SortSelectorTestDbContext> options)
        : DbContext(options)
    {
        public DbSet<SortParentEntity> Parents => Set<SortParentEntity>();
        public DbSet<SortChildEntity> Children => Set<SortChildEntity>();
        public DbSet<SortGrandChildEntity> GrandChildren => Set<SortGrandChildEntity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SortParentEntity>()
                .HasMany(p => p.Children)
                .WithOne()
                .HasForeignKey(c => c.ParentId);

            modelBuilder.Entity<SortChildEntity>()
                .HasMany(c => c.PublicGrandChildren)
                .WithOne();

            modelBuilder.Entity<SortChildEntity>()
                .HasMany<SortGrandChildEntity>(nameof(SortChildEntity.InternalGrandChildren))
                .WithOne();
        }
    }

    private class GenericBase<T1, T2>
    {
        public T1? First { get; set; }
        public T2? Second { get; set; }
    }

    private sealed class ConcreteDerived : GenericBase<string, int>;

    private class NarrowDerived<T> : GenericBase<string, T>;

    private class SingleGenericBase<T>
    {
        public T? Value { get; set; }
    }

    private class WideDerived<T1, T2> : SingleGenericBase<T2>;

    private interface ISampleGenericInterface<T>
    {
        T Value { get; }
    }

    private sealed class MultiInterfaceClass : IDisposable, ISampleGenericInterface<string>
    {
        public string Value => string.Empty;
        public void Dispose() { }
    }

    private sealed class NullableInterfaceClass : IDisposable, ISampleGenericInterface<string?>
    {
        public string? Value => null;
        public void Dispose() { }
    }

    private sealed class ValueTypeInterfaceClass : ISampleGenericInterface<int>
    {
        public int Value => 42;
    }

    private sealed class ReflectionHolder
    {
        public NarrowDerived<string?> NarrowProp { get; set; } = new();
        public WideDerived<int, string?> WideProp { get; set; } = new();
    }

    private sealed class NestedItem
    {
        public string Name { get; set; } = string.Empty;
        public int Score { get; set; }
    }

    private sealed class NestedGroup
    {
        public List<NestedItem> Items { get; set; } = [];
    }

    private sealed class NestedRoot
    {
        public string Label { get; set; } = string.Empty;
        public List<NestedGroup> Groups { get; set; } = [];
        public IQueryable<NestedItem> QueryableItems { get; set; } = Enumerable.Empty<NestedItem>().AsQueryable();
    }

    private sealed class ParameterAndMethodVisitor : ExpressionVisitor
    {
        public HashSet<string> ParameterNames { get; } = [];
        public List<(Type DeclaringType, string MethodName)> MethodCalls { get; } = [];

        protected override Expression VisitParameter(ParameterExpression node)
        {
            if (node.Name is not null)
                ParameterNames.Add(node.Name);
            return base.VisitParameter(node);
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Method.DeclaringType is not null)
                MethodCalls.Add((node.Method.DeclaringType, node.Method.Name));
            return base.VisitMethodCall(node);
        }
    }

    #endregion

    [Fact]
    public void ColumnSelectors_CacheColumnsPerEntityType_AndSupportFastLookups()
    {
        using var dbContext = GetDatabaseContext();
        var userEntityType = dbContext.Model.FindEntityType(typeof(User))!;

        var filterColumns1 = FilterColumnSelector.GetColumns(userEntityType);
        var filterColumns2 = FilterColumnSelector.GetColumns(userEntityType);
        filterColumns1.Should().BeSameAs(filterColumns2);

        FilterColumnSelector.IsColumnValidByReadablePath(userEntityType, nameof(User.UserName)).Should().BeTrue();
        FilterColumnSelector.IsColumnValidByActualPath(userEntityType, nameof(User.UserName)).Should().BeTrue();
        FilterColumnSelector.TryGetColumnByReadablePath(userEntityType, nameof(User.UserName), out var filterCol)
            .Should().BeTrue();
        filterCol.Should().NotBeNull();
        FilterColumnSelector.GetColumnByReadablePath(userEntityType, nameof(User.UserName))
            .Should().BeSameAs(filterCol);
        FilterColumnSelector.TryGetColumnByReadablePath(userEntityType, "DoesNotExist", out _)
            .Should().BeFalse();
        var missingFilterAct = () => FilterColumnSelector.GetColumnByReadablePath(userEntityType, "DoesNotExist");
        missingFilterAct.Should().Throw<InvalidOperationException>();

        var sortColumns1 = SortColumnSelector.GetColumns(userEntityType);
        var sortColumns2 = SortColumnSelector.GetColumns(userEntityType);
        sortColumns1.Should().BeSameAs(sortColumns2);

        SortColumnSelector.IsColumnValidByReadablePath(userEntityType, nameof(User.UserName)).Should().BeTrue();
        SortColumnSelector.IsColumnValidByActualPath(userEntityType, nameof(User.UserName)).Should().BeTrue();
        SortColumnSelector.TryGetColumnByReadablePath(userEntityType, nameof(User.UserName), out var sortCol)
            .Should().BeTrue();
        sortCol.Should().NotBeNull();
        SortColumnSelector.GetColumnsByReadablePath(userEntityType, nameof(User.UserName))
            .Should().BeSameAs(sortCol);
        SortColumnSelector.TryGetColumnByReadablePath(userEntityType, "DoesNotExist", out _)
            .Should().BeFalse();
        var missingSortAct = () => SortColumnSelector.GetColumnsByReadablePath(userEntityType, "DoesNotExist");
        missingSortAct.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void RelationFilteringTransform_MaterializesResultArrays()
    {
        using var dbContext = GetDatabaseContext();
        var userEntityType = dbContext.Model.FindEntityType(typeof(User))!;
        var transform = new RelationFilteringTransform();

        var input = FilterColumnSelector.GetColumns(userEntityType);
        var output = transform.Transform(userEntityType, input);

        output.Should().BeOfType<FilteringItem[][]>();
    }

    [Fact]
    public void Filtering_PrecomputesTransforms_AndIncludesDualInterfaceTransformInBoth()
    {
        Filtering.SortTransforms.Should().BeSameAs(Filtering.SortTransforms);
        Filtering.FilterTransforms.Should().BeSameAs(Filtering.FilterTransforms);

        var general = new GeneralTransform();
        var filterOnly = new FilterOnlyTransform();
        var sortOnly = new SortOnlyTransform();
        var dual = new DualTransform();

        Filtering.IsFilterTransform(general).Should().BeTrue();
        Filtering.IsSortTransform(general).Should().BeTrue();

        Filtering.IsFilterTransform(filterOnly).Should().BeTrue();
        Filtering.IsSortTransform(filterOnly).Should().BeFalse();

        Filtering.IsFilterTransform(sortOnly).Should().BeFalse();
        Filtering.IsSortTransform(sortOnly).Should().BeTrue();

        Filtering.IsFilterTransform(dual).Should().BeTrue();
        Filtering.IsSortTransform(dual).Should().BeTrue();
    }

    [Fact]
    public void SortColumnSelector_HandlesFloatNullableNonPublicNavAndExcludesArbitraryEnumerableForSum()
    {
        var options = new DbContextOptionsBuilder<SortSelectorTestDbContext>()
            .UseInMemoryDatabase($"SortSelectorTest_{Guid.NewGuid()}")
            .Options;
        using var ctx = new SortSelectorTestDbContext(options);
        var parentEntityType = ctx.Model.FindEntityType(typeof(SortParentEntity))!;

        var actualPaths = SortColumnSelector.GetColumns(parentEntityType)
            .Select(c => c.GetActualPath())
            .ToArray();

        actualPaths.Should().Contain($"{nameof(SortParentEntity.Children)}.{nameof(SortChildEntity.Rating)}");
        actualPaths.Should().Contain($"{nameof(SortParentEntity.Children)}.{nameof(SortChildEntity.NullableRating)}");
        actualPaths.Should().Contain($"{nameof(SortParentEntity.Children)}.{nameof(SortChildEntity.NullableCount)}");
        actualPaths.Should().Contain($"{nameof(SortParentEntity.Children)}.{nameof(SortChildEntity.PublicGrandChildren)}");

        actualPaths.Should().NotContain($"{nameof(SortParentEntity.Children)}.{nameof(SortChildEntity.Scores)}");
        actualPaths.Should().NotContain($"{nameof(SortParentEntity.Children)}.{nameof(SortChildEntity.InternalGrandChildren)}");
    }

    [Fact]
    public void FilterColumnSelector_GetFilterTypes_AvoidsUntranslatableTextFiltersOnNonStringAndNonStringCollections()
    {
        var intListFilters = FilterColumnSelector.GetFilterTypes(typeof(List<int>)).ToArray();
        intListFilters.Should().Equal(FilterType.Strict);
        intListFilters.Should().NotContain(FilterType.Like);
        intListFilters.Should().NotContain(FilterType.WebSearch);

        var intFilters = FilterColumnSelector.GetFilterTypes(typeof(int)).ToArray();
        intFilters.Should().Contain([FilterType.Strict, FilterType.Bigger, FilterType.Smaller, FilterType.BiggerOrEqual, FilterType.SmallerOrEqual]);
        intFilters.Should().NotContain(FilterType.Like);
        intFilters.Should().NotContain(FilterType.Contains);
        intFilters.Should().NotContain(FilterType.WebSearch);

        var nullableDateFilters = FilterColumnSelector.GetFilterTypes(typeof(DateTime?)).ToArray();
        nullableDateFilters.Should().BeEquivalentTo(intFilters);

        var stringFilters = FilterColumnSelector.GetFilterTypes(typeof(string)).ToArray();
        stringFilters.Should().Contain([FilterType.Strict, FilterType.Like, FilterType.InsensitiveContains, FilterType.Bigger, FilterType.WebSearch]);

        var stringListFilters = FilterColumnSelector.GetFilterTypes(typeof(List<string>)).ToArray();
        stringListFilters.Should().Contain([FilterType.Strict, FilterType.Like, FilterType.WebSearch]);
        stringListFilters.Should().NotContain(FilterType.Bigger);

        var tsVectorFilters = FilterColumnSelector.GetFilterTypes(typeof(NpgsqlTsVector)).ToArray();
        tsVectorFilters.Should().BeEquivalentTo([
            FilterType.WebSearch,
            FilterType.OrderedWebSearch,
            FilterType.DescendingOrderedWebSearch
        ]);
    }

    [Fact]
    public void NullabilityInfoContextExtensions_HandlesConcreteBaseDifferentAritiesAndInterfacesSafely()
    {
        var context = new NullabilityInfoContext();

        // Bug 1: ConcreteDerived -> GenericBase<string, int> should not contain null generic args
        var concreteBaseInfo = context.SubClassCreate(typeof(ConcreteDerived), typeof(GenericBase<,>));
        concreteBaseInfo.GenericTypeArguments.Should().HaveCount(2);
        concreteBaseInfo.GenericTypeArguments.Should().NotContainNulls();
        concreteBaseInfo.GenericTypeArguments[0].Type.Should().Be(typeof(string));
        concreteBaseInfo.GenericTypeArguments[1].Type.Should().Be(typeof(int));

        // Bug 2: Different generic arities between type and subClass (1 -> 2 and 2 -> 1)
        var narrowPropInfo = context.Create(typeof(ReflectionHolder).GetProperty(nameof(ReflectionHolder.NarrowProp))!);
        var narrowSubInfo = context.SubClassCreate(narrowPropInfo, typeof(GenericBase<,>));
        narrowSubInfo.GenericTypeArguments.Should().HaveCount(2);
        narrowSubInfo.GenericTypeArguments.Should().NotContainNulls();
        narrowSubInfo.GenericTypeArguments[1].ReadState.Should().Be(NullabilityState.Nullable);

        var widePropInfo = context.Create(typeof(ReflectionHolder).GetProperty(nameof(ReflectionHolder.WideProp))!);
        var wideSubInfo = context.SubClassCreate(widePropInfo, typeof(SingleGenericBase<>));
        wideSubInfo.GenericTypeArguments.Should().ContainSingle();
        wideSubInfo.GenericTypeArguments[0].ReadState.Should().Be(NullabilityState.Nullable);

        // Bug 3 & 4: Non-generic interface (IDisposable) alongside generic interface, missing NullableAttribute, and single-byte NullableAttribute
        var nonNullInterfaceInfo = context.SubClassCreate(typeof(MultiInterfaceClass), typeof(ISampleGenericInterface<>));
        nonNullInterfaceInfo.GenericTypeArguments.Should().ContainSingle();
        nonNullInterfaceInfo.GenericTypeArguments[0].Type.Should().Be(typeof(string));
        nonNullInterfaceInfo.GenericTypeArguments[0].ReadState.Should().Be(NullabilityState.NotNull);

        var nullableInterfaceInfo = context.SubClassCreate(typeof(NullableInterfaceClass), typeof(ISampleGenericInterface<>));
        nullableInterfaceInfo.GenericTypeArguments.Should().ContainSingle();
        nullableInterfaceInfo.GenericTypeArguments[0].Type.Should().Be(typeof(string));
        nullableInterfaceInfo.GenericTypeArguments[0].ReadState.Should().Be(NullabilityState.Nullable);

        var valueTypeInterfaceInfo = context.SubClassCreate(typeof(ValueTypeInterfaceClass), typeof(ISampleGenericInterface<>));
        valueTypeInterfaceInfo.GenericTypeArguments.Should().ContainSingle();
        valueTypeInterfaceInfo.GenericTypeArguments[0].Type.Should().Be(typeof(int));
    }

    [Fact]
    public void QueryableExtensions_NestedCollections_PropagateParamIndexAndUseConsistentSumTarget()
    {
        var roots = new List<NestedRoot>
        {
            new()
            {
                Label = "Low",
                Groups = [new NestedGroup { Items = [new NestedItem { Name = "Alpha", Score = 2 }] }],
                QueryableItems = new List<NestedItem> { new() { Name = "Alpha", Score = 2 } }.AsQueryable()
            },
            new()
            {
                Label = "High",
                Groups = [new NestedGroup { Items = [new NestedItem { Name = "Beta", Score = 10 }] }],
                QueryableItems = new List<NestedItem> { new() { Name = "Beta", Score = 10 } }.AsQueryable()
            }
        }.AsQueryable();

        var filtered = roots.Filter(new Filter("Beta", "Groups.Items.Name", FilterType.Strict));
        var filterVisitor = new ParameterAndMethodVisitor();
        filterVisitor.Visit(filtered.Expression);
        filterVisitor.ParameterNames.Count.Should().BeGreaterThanOrEqualTo(3);
        filtered.ToList().Should().ContainSingle().Which.Label.Should().Be("High");

        var sortedNested = roots.Sort("Groups.Items.Score", isAscending: false);
        var sortVisitor = new ParameterAndMethodVisitor();
        sortVisitor.Visit(sortedNested.Expression);
        sortVisitor.ParameterNames.Count.Should().BeGreaterThanOrEqualTo(3);
        sortedNested.ToList().First().Label.Should().Be("High");

        var sortedQueryableSum = roots.Sort("QueryableItems.Score", isAscending: false);
        var queryableSumVisitor = new ParameterAndMethodVisitor();
        queryableSumVisitor.Visit(sortedQueryableSum.Expression);
        queryableSumVisitor.MethodCalls.Should().Contain((typeof(Queryable), "Sum"));
        sortedQueryableSum.ToList().First().Label.Should().Be("High");
    }
}
