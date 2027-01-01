using System.Diagnostics;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using WebApiForHikka.WebApi.Middlewares;

namespace WebApiForHikka.Test.Middlewares;

public class GlobalExceptionHandlerMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WhenNextSucceeds_DoesNotModifyResponseOrLogError()
    {
        var loggerMock = new Mock<ILogger<GlobalExceptionHandlerMiddleware>>();
        var middleware = new GlobalExceptionHandlerMiddleware(loggerMock.Object);
        var context = new DefaultHttpContext();
        var nextCalled = false;

        await middleware.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        nextCalled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        loggerMock.Invocations.Should().BeEmpty();
    }

    [Fact]
    public async Task InvokeAsync_WhenExceptionThrown_ReturnsProblemJsonWithTraceIdentifierAndLogsException()
    {
        var loggerMock = new Mock<ILogger<GlobalExceptionHandlerMiddleware>>();
        var middleware = new GlobalExceptionHandlerMiddleware(loggerMock.Object);

        var context = new DefaultHttpContext
        {
            TraceIdentifier = "trace-fallback-123"
        };
        context.Request.Path = "/api/v1/anime";
        context.Response.Body = new MemoryStream();

        var expectedException = new InvalidOperationException("Boom", new Exception("Inner boom"));
        var previousActivity = Activity.Current;
        Activity.Current = null;

        try
        {
            await middleware.InvokeAsync(context, _ => throw expectedException);
        }
        finally
        {
            Activity.Current = previousActivity;
        }

        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        context.Response.ContentType.Should().StartWith("application/problem+json");

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var problemDetails = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            context.Response.Body,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        problemDetails.Should().NotBeNull();
        problemDetails!.Status.Should().Be(StatusCodes.Status500InternalServerError);
        problemDetails.Title.Should().Be("Internal Server Error");
        problemDetails.Instance.Should().Be("/api/v1/anime");
        problemDetails.Detail.Should().Contain("trace-fallback-123");
        problemDetails.Extensions.Should().ContainKey("traceId");
        problemDetails.Extensions["traceId"]?.ToString().Should().Be("trace-fallback-123");

        loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains("trace-fallback-123")),
                expectedException,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_WhenActivityCurrentExists_UsesActivityIdAsTraceId()
    {
        var loggerMock = new Mock<ILogger<GlobalExceptionHandlerMiddleware>>();
        var middleware = new GlobalExceptionHandlerMiddleware(loggerMock.Object);

        var context = new DefaultHttpContext
        {
            TraceIdentifier = "ignored-trace-identifier"
        };
        context.Request.Path = "/api/v1/tag";
        context.Response.Body = new MemoryStream();

        using var activity = new Activity("TestRequest").Start();

        await middleware.InvokeAsync(context, _ => throw new Exception("Activity test"));

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var problemDetails = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            context.Response.Body,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        problemDetails.Should().NotBeNull();
        problemDetails!.Detail.Should().Contain(activity.Id!);
        problemDetails.Extensions["traceId"]?.ToString().Should().Be(activity.Id);
    }

    [Fact]
    public async Task InvokeAsync_WhenResponseHasStarted_LogsAndRethrowsWithoutWritingBody()
    {
        var loggerMock = new Mock<ILogger<GlobalExceptionHandlerMiddleware>>();
        var middleware = new GlobalExceptionHandlerMiddleware(loggerMock.Object);

        var features = new FeatureCollection();
        features.Set<IHttpRequestFeature>(new HttpRequestFeature());
        features.Set<IHttpResponseFeature>(new StartedHttpResponseFeature());
        var bodyStream = new MemoryStream();
        features.Set<IHttpResponseBodyFeature>(new StreamResponseBodyFeature(bodyStream));

        var context = new DefaultHttpContext(features);
        var expectedException = new InvalidOperationException("Already started");

        var act = () => middleware.InvokeAsync(context, _ => throw expectedException);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Already started");
        bodyStream.Length.Should().Be(0);

        loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                expectedException,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    private sealed class StartedHttpResponseFeature : IHttpResponseFeature
    {
        public int StatusCode { get; set; } = StatusCodes.Status200OK;
        public string? ReasonPhrase { get; set; }
        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();
        public Stream Body { get; set; } = Stream.Null;
        public bool HasStarted => true;

        public void OnStarting(Func<object, Task> callback, object state) { }
        public void OnCompleted(Func<object, Task> callback, object state) { }
    }
}
