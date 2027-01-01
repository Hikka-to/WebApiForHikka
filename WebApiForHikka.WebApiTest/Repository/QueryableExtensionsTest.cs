using System.Linq.Expressions;
using FluentAssertions;
using WebApiForHikka.Domain;
using WebApiForHikka.EfPersistence.Extensions;

namespace WebApiForHikka.Test.Repository;

public class QueryableExtensionsTest
{
    private enum SampleStatus
    {
        Draft = 0,
        Published = 1,
        Archived = 2
    }

    private sealed class SampleChild
    {
        public string Name { get; set; } = string.Empty;
    }

    private sealed class SampleEntity
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int Count { get; set; }
        public long? ExternalId { get; set; }
        public uint? Rating { get; set; }
        public DateTime? PublishedAt { get; set; }
        public SampleStatus Status { get; set; }
        public SampleStatus? OptionalStatus { get; set; }
        public string? ReadOnlyNullable { get; }
        public List<SampleChild> Children { get; set; } = [];

        public SampleEntity(string? readOnlyNullable = null)
        {
            ReadOnlyNullable = readOnlyNullable;
        }
    }

    private static IQueryable<SampleEntity> CreateSampleData()
    {
        return new List<SampleEntity>
        {
            new("alpha")
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000001"),
                Title = "First Anime",
                Count = 10,
                ExternalId = 100L,
                Rating = 5u,
                PublishedAt = new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Utc),
                Status = SampleStatus.Draft,
                OptionalStatus = SampleStatus.Draft,
                Children = [new SampleChild { Name = "Action" }]
            },
            new()
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000002"),
                Title = "Second Anime",
                Count = 20,
                ExternalId = null,
                Rating = null,
                PublishedAt = null,
                Status = SampleStatus.Published,
                OptionalStatus = null,
                Children = [new SampleChild { Name = "Comedy" }]
            },
            new("gamma")
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000003"),
                Title = "Third Anime",
                Count = 30,
                ExternalId = 300L,
                Rating = 9u,
                PublishedAt = new DateTime(2025, 6, 1, 12, 0, 0, DateTimeKind.Utc),
                Status = SampleStatus.Archived,
                OptionalStatus = SampleStatus.Archived,
                Children = [new SampleChild { Name = "Drama" }]
            }
        }.AsQueryable();
    }

    [Fact]
    public void Filter_NullableDateTime_DoesNotCrashAndFiltersCorrectly()
    {
        var data = CreateSampleData();

        var result = data.Filter(new Filter(
            SearchTerm: "2024-06-01T00:00:00Z",
            Column: nameof(SampleEntity.PublishedAt),
            FilterType: FilterType.Bigger)).ToList();

        result.Should().ContainSingle()
            .Which.Title.Should().Be("Third Anime");
    }

    [Fact]
    public void Filter_NullableLongAndUint_StrictAndComparison_WorkWithoutCrash()
    {
        var data = CreateSampleData();

        var strictLong = data.Filter(new Filter(
            SearchTerm: "100",
            Column: nameof(SampleEntity.ExternalId),
            FilterType: FilterType.Strict)).ToList();
        strictLong.Should().ContainSingle().Which.Title.Should().Be("First Anime");

        var biggerUint = data.Filter(new Filter(
            SearchTerm: "6",
            Column: nameof(SampleEntity.Rating),
            FilterType: FilterType.BiggerOrEqual)).ToList();
        biggerUint.Should().ContainSingle().Which.Title.Should().Be("Third Anime");
    }

    [Fact]
    public void Filter_ReadOnlyNullableProperty_HandlesNullSafely()
    {
        var data = CreateSampleData();

        var result = data.Filter(new Filter(
            SearchTerm: "alpha",
            Column: nameof(SampleEntity.ReadOnlyNullable),
            FilterType: FilterType.Strict)).ToList();

        result.Should().ContainSingle().Which.Title.Should().Be("First Anime");
    }

    [Fact]
    public void Sort_NullableValueTypes_DoesNotCrash()
    {
        var data = CreateSampleData();

        var sorted = data.Sort(nameof(SampleEntity.PublishedAt), isAscending: false).ToList();

        sorted.Should().HaveCount(3);
        sorted[0].Title.Should().Be("Third Anime");
    }

    [Fact]
    public void Filter_EmptyFilterGroup_ReturnsSourceUnchanged()
    {
        var data = CreateSampleData();

        var filtered = data.Filter([]);

        filtered.Should().BeSameAs(data);
        filtered.ToList().Should().HaveCount(3);
    }

    [Fact]
    public void Filter_Enum_StrictAndComparison_ParseCaseInsensitively()
    {
        var data = CreateSampleData();

        var byName = data.Filter(new Filter(
            SearchTerm: "published",
            Column: nameof(SampleEntity.Status),
            FilterType: FilterType.Strict)).ToList();
        byName.Should().ContainSingle().Which.Title.Should().Be("Second Anime");

        var nullableEnum = data.Filter(new Filter(
            SearchTerm: "Archived",
            Column: nameof(SampleEntity.OptionalStatus),
            FilterType: FilterType.Strict)).ToList();
        nullableEnum.Should().ContainSingle().Which.Title.Should().Be("Third Anime");

        var biggerThanDraft = data.Filter(new Filter(
            SearchTerm: "Draft",
            Column: nameof(SampleEntity.Status),
            FilterType: FilterType.Bigger)).ToList();
        biggerThanDraft.Should().HaveCount(2);
    }

    [Fact]
    public void Filter_InvalidEnumOrDateTime_ThrowsArgumentException()
    {
        var data = CreateSampleData();

        var invalidEnum = () => data.Filter(new Filter(
            SearchTerm: "NotARealStatus",
            Column: nameof(SampleEntity.Status),
            FilterType: FilterType.Bigger));
        invalidEnum.Should().Throw<ArgumentException>();

        var invalidDate = () => data.Filter(new Filter(
            SearchTerm: "not-a-date",
            Column: nameof(SampleEntity.PublishedAt),
            FilterType: FilterType.Bigger));
        invalidDate.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Filter_StrictOnNonStringTypes_UsesTypedEqualityWithoutToString()
    {
        var data = CreateSampleData();

        var query = data.Filter(new Filter(
            SearchTerm: "20",
            Column: nameof(SampleEntity.Count),
            FilterType: FilterType.Strict));

        var visitor = new ExpressionInspectorVisitor();
        visitor.Visit(query.Expression);

        visitor.CalledMethods.Should().NotContain("ToString");
        query.ToList().Should().ContainSingle().Which.Title.Should().Be("Second Anime");
    }

    [Fact]
    public void Filter_WrapsRuntimeValuesInValueHolder_NotBareConstants()
    {
        var data = CreateSampleData();

        var strictQuery = data.Filter(new Filter("First Anime", nameof(SampleEntity.Title), FilterType.Strict));
        var startsWithQuery = data.Filter(new Filter("First", nameof(SampleEntity.Title), FilterType.StartsWith));
        var biggerQuery = data.Filter(new Filter("15", nameof(SampleEntity.Count), FilterType.Bigger));

        foreach (var query in new[] { strictQuery, startsWithQuery, biggerQuery })
        {
            var inspector = new ExpressionInspectorVisitor();
            inspector.Visit(query.Expression);

            inspector.HasValueHolderMemberAccess.Should().BeTrue();
            inspector.BareStringConstants.Should().NotContain("First Anime");
            inspector.BareStringConstants.Should().NotContain("First");
            inspector.BareIntConstants.Should().NotContain(15);
        }
    }

    [Fact]
    public void Filter_MultipleFiltersInGroup_UsesOrElseAndPreservesOrderedQueryable()
    {
        var data = CreateSampleData();

        var filters = new[]
        {
            new Filter("Action", "Children.Name", FilterType.OrderedWebSearch),
            new Filter("Drama", "Children.Name", FilterType.DescendingOrderedWebSearch)
        };

        var query = data.Filter(filters);

        typeof(IOrderedQueryable<SampleEntity>).IsAssignableFrom(query.Expression.Type)
            .Should().BeTrue();

        var inspector = new ExpressionInspectorVisitor();
        inspector.Visit(query.Expression);

        inspector.BinaryNodeTypes.Should().Contain(ExpressionType.OrElse);
        inspector.BinaryNodeTypes.Should().NotContain(ExpressionType.Or);
        inspector.CalledMethods.Should().Contain("Max");
        inspector.CalledMethods.Count(m => m == "Where").Should().Be(1);
    }

    private sealed class ExpressionInspectorVisitor : ExpressionVisitor
    {
        public List<string> CalledMethods { get; } = [];
        public List<ExpressionType> BinaryNodeTypes { get; } = [];
        public List<string> BareStringConstants { get; } = [];
        public List<int> BareIntConstants { get; } = [];
        public bool HasValueHolderMemberAccess { get; private set; }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            CalledMethods.Add(node.Method.Name);
            return base.VisitMethodCall(node);
        }

        protected override Expression VisitBinary(BinaryExpression node)
        {
            BinaryNodeTypes.Add(node.NodeType);
            return base.VisitBinary(node);
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.Member.Name == "Value" &&
                node.Expression is ConstantExpression constant &&
                constant.Type.Name.StartsWith("ValueHolder", StringComparison.Ordinal))
            {
                HasValueHolderMemberAccess = true;
            }

            return base.VisitMember(node);
        }

        protected override Expression VisitConstant(ConstantExpression node)
        {
            if (node.Value is string str)
                BareStringConstants.Add(str);
            else if (node.Value is int i)
                BareIntConstants.Add(i);

            return base.VisitConstant(node);
        }
    }
}
