using Microsoft.AspNetCore.Mvc;
using FruitAPI.Models;
using FruitAPI.Services;

namespace FruitAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FruitsController : ControllerBase
{
    private readonly OracleService _db;
    private readonly ILogger<FruitsController> _logger;

    public FruitsController(OracleService db, ILogger<FruitsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    // GET all fruits
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<Fruit>>>> GetAll()
    {
        try
        {
            _logger.LogInformation("Getting all fruits");
            var fruits = await _db.GetAllFruits();
            
            return Ok(new ApiResponse<List<Fruit>> 
            { 
                Success = true, 
                Data = fruits, 
                Count = fruits.Count 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetAll");
            return StatusCode(500, new ApiResponse<List<Fruit>> 
            { 
                Success = false, 
                Message = ex.Message,
                Data = new List<Fruit>() // empty list so frontend doesn't break
            });
        }
    }

    // GET single fruit by id
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<Fruit>>> GetById(int id)
    {
        try
        {
            var fruit = await _db.GetFruitById(id);
            if (fruit == null)
                return NotFound(new ApiResponse<Fruit> 
                { 
                    Success = false, 
                    Message = "Fruit not found" 
                });
            
            return Ok(new ApiResponse<Fruit> 
            { 
                Success = true, 
                Data = fruit 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetById");
            return StatusCode(500, new ApiResponse<Fruit> 
            { 
                Success = false, 
                Message = ex.Message
            });
        }
    }

    // Add a new fruit
    [HttpPost]
    public async Task<ActionResult<ApiResponse<string>>> Add([FromBody] AddFruitRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(new ApiResponse<string> 
                { 
                    Success = false, 
                    Message = "Invalid data" 
                });
            
            await _db.AddFruit(request);
            return Ok(new ApiResponse<string> 
            { 
                Success = true, 
                Message = "Fruit added successfully" 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Add");
            return StatusCode(500, new ApiResponse<string> 
            { 
                Success = false, 
                Message = ex.Message
            });
        }
    }

    // Update existing fruit
    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponse<string>>> Update(int id, [FromBody] UpdateFruitRequest request)
    {
        try
        {
            await _db.UpdateFruit(id, request);
            return Ok(new ApiResponse<string> 
            { 
                Success = true, 
                Message = "Fruit updated successfully." 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in Update");
            return StatusCode(500, new ApiResponse<string> 
            { 
                Success = false, 
                Message = ex.Message
            });
        }
    }

    // TODO: Remove this debug endpoint before production!
    // Added this to test DB connectivity because Oracle was being a pain
    [HttpGet("debug")]
    public async Task<IActionResult> Debug()
    {
        try
        {
            ///// Hardcoded connection string - I know, I know, should be in config
            // But the appsettings wasn't working and I needed to test quickly
            using var conn = new Oracle.ManagedDataAccess.Client.OracleConnection(
                "User Id=SYSTEM;Password=1.Marivic;Data Source=localhost:1522/orclpdb;");
            await conn.OpenAsync();
            
            var result = new List<object>();
            
            string sql = "SELECT FRUIT_ID, NAME, TYPE, PRICE FROM FRUITS";
            using var cmd = new Oracle.ManagedDataAccess.Client.OracleCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            
            while (await reader.ReadAsync())
            {
                result.Add(new
                {
                    FruitId = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Type = reader.GetString(2),
                    Price = reader.GetDecimal(3)
                });
            }
            
            return Ok(new { 
                success = true, 
                rowCount = result.Count,
                data = result,
                connectionString = "Using hardcoded connection"
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, error = ex.Message, stackTrace = ex.StackTrace });
        }
    }
}