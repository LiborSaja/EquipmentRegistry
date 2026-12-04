using System.Net;
using System.Net.Http.Json;
using System.Text;
using EquipmentRegistry.Common.Constants;
using EquipmentRegistry.Common.Dto;
using EquipmentRegistry.Common.Enums;
using EquipmentRegistry.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace EquipmentRegistry.IntegrationTests;

public class EquipmentWriteTests() : ApiTestBase(BaseDataSetPath)
{
    [Fact]
    public async Task Create_WithValidRequest_ReturnsCreatedRecordAndListsIt()
    {
        var request = CreateValidRequest("INV-0500");

        using var response = await Client.PostAsJsonAsync("/api/equipment", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<EquipmentDetailDto>();
        Assert.NotNull(created);
        Assert.Equal("INV-0500", created.InventoryNumber);
        Assert.Equal(1, created.Version);
        Assert.Equal($"/api/equipment/{created.Id}", response.Headers.Location?.AbsolutePath);
        var page = await Client.GetFromJsonAsync<PagedResult<EquipmentListItemDto>>("/api/equipment?search=INV-0500");
        Assert.NotNull(page);
        Assert.Single(page.Items);
    }

    [Fact]
    public async Task Create_WithInventoryNumberOfCancelledRecord_ReturnsValidationProblemAtInventoryNumber()
    {
        var request = CreateValidRequest("INV-0900");

        using var response = await Client.PostAsJsonAsync("/api/equipment", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(ErrorMessages.ValidationFailed, problem.Title);
        Assert.Equal([ErrorMessages.InventoryNumberDuplicate], problem.Errors[FieldNames.InventoryNumber]);
    }

    [Fact]
    public async Task Create_WithInvalidValues_ReturnsValidationProblemPerField()
    {
        var request = CreateValidRequest("INV-12");
        request.Name = null;

        using var response = await Client.PostAsJsonAsync("/api/equipment", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains(FieldNames.InventoryNumber, problem.Errors.Keys);
        Assert.Contains(FieldNames.Name, problem.Errors.Keys);
    }

    [Theory]
    [InlineData("{ \"purchasePrice\": \"abc\" }")]
    [InlineData("{ \"status\": \"Broken\" }")]
    [InlineData("{ \"purchaseDate\": \"2026-13-45\" }")]
    [InlineData("{ \"name\": ")]
    public async Task Create_WithMalformedJson_ReturnsValidationProblem(string json)
    {
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await Client.PostAsync("/api/equipment", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.NotEmpty(problem.Errors);
    }

    [Fact]
    public async Task Update_WithValidRequest_ReturnsUpdatedRecordAndPersistsIt()
    {
        var request = await LoadAsRequestAsync(TestDataIds.Inv0003Id);
        request.Name = "HP EliteBook renamed by test";

        using var response = await Client.PutAsJsonAsync($"/api/equipment/{TestDataIds.Inv0003Id}", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<EquipmentDetailDto>();
        Assert.NotNull(updated);
        Assert.Equal("HP EliteBook renamed by test", updated.Name);
        Assert.Equal(2, updated.Version);
        var storedJson = await File.ReadAllTextAsync(Path.Combine(DataDirectory, "equipment.json"));
        Assert.Contains("HP EliteBook renamed by test", storedJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Update_WithoutVersion_ReturnsValidationProblemAtVersion()
    {
        var request = await LoadAsRequestAsync(TestDataIds.Inv0003Id);
        request.Version = null;

        using var response = await Client.PutAsJsonAsync($"/api/equipment/{TestDataIds.Inv0003Id}", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal([ErrorMessages.VersionRequired], problem.Errors[FieldNames.Version]);
    }

    [Fact]
    public async Task Update_WithStaleVersion_ReturnsConflict()
    {
        var request = await LoadAsRequestAsync(TestDataIds.Inv0034Id);
        request.Version = 1;

        using var response = await Client.PutAsJsonAsync($"/api/equipment/{TestDataIds.Inv0034Id}", request);

        await AssertConflictAsync(response, ErrorMessages.ConcurrencyConflict);
    }

    [Fact]
    public async Task Update_WithUnknownId_ReturnsNotFoundProblem()
    {
        var request = CreateValidRequest("INV-0500");
        request.Version = 1;

        using var response = await Client.PutAsJsonAsync($"/api/equipment/{Guid.NewGuid()}", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(ErrorMessages.EquipmentNotFound, problem.Title);
    }

    [Fact]
    public async Task Delete_WithStaleVersion_ReturnsConflict()
    {
        using var response = await Client.DeleteAsync($"/api/equipment/{TestDataIds.Inv0034Id}?version=1");

        await AssertConflictAsync(response, ErrorMessages.ConcurrencyConflict);
    }

    [Fact]
    public async Task Delete_AssignedEquipment_ReturnsConflict()
    {
        var current = await Client.GetFromJsonAsync<EquipmentDetailDto>($"/api/equipment/{TestDataIds.Inv0001Id}");
        Assert.NotNull(current);

        using var response = await Client.DeleteAsync($"/api/equipment/{TestDataIds.Inv0001Id}?version={current.Version}");

        await AssertConflictAsync(response, ErrorMessages.CannotDeleteAssigned);
    }

    [Fact]
    public async Task Delete_WithoutVersion_ReturnsValidationProblemAtVersion()
    {
        using var response = await Client.DeleteAsync($"/api/equipment/{TestDataIds.Inv0003Id}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains(FieldNames.Version, problem.Errors.Keys);
    }

    [Fact]
    public async Task Delete_WithCurrentVersion_CancelsRecord()
    {
        using var response = await Client.DeleteAsync($"/api/equipment/{TestDataIds.Inv0003Id}?version=1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var deleted = await response.Content.ReadFromJsonAsync<EquipmentDetailDto>();
        Assert.NotNull(deleted);
        Assert.True(deleted.IsDeleted);
        Assert.Equal(EquipmentApiFactory.Now, deleted.DeletedAt);
        var page = await Client.GetFromJsonAsync<PagedResult<EquipmentListItemDto>>("/api/equipment");
        Assert.NotNull(page);
        Assert.Equal(36, page.TotalCount);
    }

    [Fact]
    public async Task Restore_CancelledRecordWithCurrentVersion_ReturnsRestoredRecord()
    {
        var current = await Client.GetFromJsonAsync<EquipmentDetailDto>($"/api/equipment/{TestDataIds.Inv0036Id}");
        Assert.NotNull(current);

        using var response = await Client.PostAsync($"/api/equipment/{TestDataIds.Inv0036Id}/restore?version={current.Version}", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var restored = await response.Content.ReadFromJsonAsync<EquipmentDetailDto>();
        Assert.NotNull(restored);
        Assert.False(restored.IsDeleted);
        Assert.Null(restored.DeletedAt);
    }

    private static SaveEquipmentRequest CreateValidRequest(string inventoryNumber)
    {
        var request = new SaveEquipmentRequest
        {
            InventoryNumber = inventoryNumber,
            Name = "Lenovo ThinkPad X1 Carbon",
            CategoryId = TestDataIds.NotebookCategoryId,
            Status = EquipmentStatus.InStock,
            PurchaseDate = new DateOnly(2026, 11, 20),
            PurchasePrice = 45990.50m,
            WarrantyUntil = new DateOnly(2029, 11, 20)
        };
        return request;
    }

    private async Task<SaveEquipmentRequest> LoadAsRequestAsync(Guid id)
    {
        var detail = await Client.GetFromJsonAsync<EquipmentDetailDto>($"/api/equipment/{id}");
        Assert.NotNull(detail);

        var request = new SaveEquipmentRequest
        {
            InventoryNumber = detail.InventoryNumber,
            Name = detail.Name,
            CategoryId = detail.CategoryId,
            Status = detail.Status,
            AssignedTo = detail.AssignedTo,
            AssignedDate = detail.AssignedDate,
            PurchaseDate = detail.PurchaseDate,
            PurchasePrice = detail.PurchasePrice,
            WarrantyUntil = detail.WarrantyUntil,
            Note = detail.Note,
            Version = detail.Version
        };
        return request;
    }

    private static async Task AssertConflictAsync(HttpResponseMessage response, string expectedMessage)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(409, problem.Status);
        Assert.Equal(expectedMessage, problem.Title);
    }
}
