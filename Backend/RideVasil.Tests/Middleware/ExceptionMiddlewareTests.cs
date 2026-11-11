using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using RideVasil.Services.Exceptions;
using RideVasil.Web.Middleware;

namespace RideVasil.Tests.Middleware
{
    // Unit tests for ExceptionMiddleware: the piece that turns an exception thrown anywhere in the
    // app into an HTTP response. A MIDDLEWARE wraps every request: it receives "next" (the rest of
    // the app) and runs code around it. Here "next" is just a lambda that throws what we choose,
    // and DefaultHttpContext is a fake request/response, so no web server is needed.
    public class ExceptionMiddlewareTests
    {
        private static async Task<(int Status, string ContentType, JsonElement Body)> Run(RequestDelegate next)
        {
            var context = new DefaultHttpContext();
            context.Response.Body = new MemoryStream();   // capture what is written to the client
            var middleware = new ExceptionMiddleware(next, NullLogger<ExceptionMiddleware>.Instance);

            await middleware.InvokeAsync(context);

            context.Response.Body.Position = 0;
            var text = await new StreamReader(context.Response.Body).ReadToEndAsync();
            var body = text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
            return (context.Response.StatusCode, context.Response.ContentType ?? "", body);
        }

        public static TheoryData<Exception, int> AppErrors => new()
        {
            { new BadRequestException("Score must be between 1 and 5"), 400 },
            { new ForbiddenException("You are not part of this ride"), 403 },
            { new NotFoundException("Ride not found"), 404 },
        };

        [Theory]
        [MemberData(nameof(AppErrors))]
        public async Task App_errors_become_the_matching_status_with_their_message(Exception error, int expectedStatus)
        {
            var (status, contentType, body) = await Run(_ => throw error);

            Assert.Equal(expectedStatus, status);
            Assert.Equal("application/json", contentType);
            // camelCase JSON, which is what the frontend reads (error.response.data.message)
            Assert.Equal(error.Message, body.GetProperty("message").GetString());
            Assert.Equal(expectedStatus, body.GetProperty("statusCode").GetInt32());
        }

        [Fact]
        public async Task An_unexpected_error_is_a_500_that_never_leaks_details()
        {
            // e.g. a database error whose message contains the connection details
            var (status, _, body) = await Run(_ => throw new InvalidOperationException("Host=db;Password=hunter2 failed"));

            Assert.Equal(500, status);
            Assert.Equal("Unexpected error", body.GetProperty("message").GetString());
            Assert.DoesNotContain("hunter2", body.GetRawText());
        }

        [Fact]
        public async Task A_request_without_errors_is_left_alone()
        {
            var (status, _, _) = await Run(context =>
            {
                context.Response.StatusCode = 201;
                return Task.CompletedTask;
            });

            Assert.Equal(201, status);
        }
    }
}
