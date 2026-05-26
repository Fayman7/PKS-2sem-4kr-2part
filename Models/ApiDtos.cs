using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ProductionManagementSystem.Models;

public record CreateMaterialDto(
    string Name,
    [Range(1, int.MaxValue)] int Quantity,
    [property: JsonPropertyName("unit")] string Unit,
    [property: JsonPropertyName("min_stock")][Range(1, int.MaxValue)] int MinStock);

public record UpdateStockDto([Range(1, int.MaxValue)] int Amount);

public record ProductMaterialLinkDto(
    [property: JsonPropertyName("material_id")] int MaterialId,
    [property: JsonPropertyName("quantity_needed")][Range(1, int.MaxValue)] int QuantityNeeded);

public record CreateProductDto(
    string Name,
    [property: JsonPropertyName("prod_time")][Range(1, int.MaxValue)] int ProdTime,
    string? Category,
    [property: JsonPropertyName("materials")] List<ProductMaterialLinkDto> Materials);

public record UpdateLineStatusDto(string Status);

public record CreateOrderDto(
    [property: JsonPropertyName("product_id")] int ProductId,
    [Range(1, int.MaxValue)] int Quantity,
    [property: JsonPropertyName("line_id")][Range(1, int.MaxValue)] int LineId);

public record UpdateProgressDto([Range(1, 100)] int Percent);

public record CalculateProductionDto(
    [property: JsonPropertyName("product_id")] int ProductId,
    [Range(1, int.MaxValue)] int Quantity);

public record ReplenishMaterialDto([Range(1, int.MaxValue)] int Amount);
