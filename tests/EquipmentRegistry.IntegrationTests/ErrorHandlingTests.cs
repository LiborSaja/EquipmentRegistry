using System.Net;
using System.Net.Http.Json;
using EquipmentRegistry.Business.Interfaces;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.IntegrationTests.Fakes;
using EquipmentRegistry.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace EquipmentRegistry.IntegrationTests;

public class ErrorHandlingTests() : ApiTestBase(BaseDataSetPath)
{
    [Theory]
    [InlineData("/api/nonexistent")]
    [InlineData("/api/equipment/not-a-guid")]
    [InlineData("/api")]
    public async Task Get_UnknownApiRoute_ReturnsNotFoundProblem(string url)
    {
        using var response = await Client.GetAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(404, problem.Status);
    }

    [Fact]
    public async Task Get_UnknownClientRoute_ReturnsClientPage()
    {
        using var response = await Client.GetAsync("/some/client/page");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Get_WhenUnexpectedExceptionIsThrown_ReturnsInternalServerErrorProblemWithoutDetails()
    {
        using var factory = Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped<ICategoryManager, ThrowingCategoryManager>();
            });
        });
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/categories");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(ThrowingCategoryManager.SecretDetail, body, StringComparison.Ordinal);
        Assert.DoesNotContain(nameof(InvalidOperationException), body, StringComparison.Ordinal);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(500, problem.Status);
        Assert.Equal(ErrorMessages.UnexpectedError, problem.Title);
        Assert.True(problem.Extensions.ContainsKey("traceId"));
    }
}
