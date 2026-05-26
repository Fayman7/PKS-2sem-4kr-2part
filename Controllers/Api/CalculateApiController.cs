using Microsoft.AspNetCore.Mvc;
using ProductionManagementSystem.Models;
using ProductionManagementSystem.Services;

namespace ProductionManagementSystem.Controllers.Api;

[ApiController]
[Route("api/calculate")]
public class CalculateApiController : ControllerBase
{
    private readonly ProductionService _production;

    public CalculateApiController(ProductionService production) => _production = production;

    [HttpPost("production")]
    public async Task<ActionResult> CalculateProduction([FromBody] CalculateProductionDto dto)
    {
        if (dto.Quantity < 1)
            return BadRequest("quantity — целое число больше 0");

        try
        {
            var minutes = await _production.CalculateProductionMinutesAsync(dto.ProductId, dto.Quantity);
            var (ok, message) = await _production.CheckMaterialsForOrderAsync(dto.ProductId, dto.Quantity);
            return Ok(new
            {
                product_id = dto.ProductId,
                quantity = dto.Quantity,
                minutes = Math.Round(minutes, 2),
                materials_ok = ok,
                materials_message = message
            });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ex.Message);
        }
    }
}
