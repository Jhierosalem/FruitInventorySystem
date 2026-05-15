using Microsoft.AspNetCore.Mvc;
using FruitAPI.Models;
using FruitAPI.Services;

namespace FruitAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly OracleService _db;

    public InventoryController(OracleService db)
    {
        _db = db;
    }

    [HttpPut("{id}/stock")]
    public async Task<ActionResult<ApiResponse<string>>> UpdateStock(int id, [FromBody] UpdateStockRequest request)
    {
        try
        {
            await _db.UpdateStock(id, request);
            return Ok(new ApiResponse<string> 
            { 
                Success = true, 
                Message = $"Stock {request.Operation.ToLower()}ed successfully" 
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new ApiResponse<string> 
            { 
                Success = false, 
                Message = ex.Message 
            });
        }
    }
    ///
}