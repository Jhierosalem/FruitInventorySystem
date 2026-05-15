using System.ComponentModel.DataAnnotations;

namespace FruitAPI.Models;

public class Fruit
{
    public int FruitId { get; set; }  // This matches FRUIT_ID
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
}

public class AddFruitRequest
{
    [Required] public string Name { get; set; } = string.Empty;
    [Required] public string Type { get; set; } = string.Empty;
    [Required] [Range(0, 999999)] public decimal Price { get; set; }
    [Required] [Range(0, int.MaxValue)] public int Stock { get; set; }
}

public class UpdateFruitRequest
{
    [Required] public string Name { get; set; } = string.Empty;
    [Required] public string Type { get; set; } = string.Empty;
    [Required] [Range(0, 999999)] public decimal Price { get; set; }
}

public class UpdateStockRequest
{
    [Required] [Range(1, int.MaxValue)] public int Quantity { get; set; }
    [Required] public string Operation { get; set; } = string.Empty;
}

public class ApiResponse<T>
{
    public bool Success { get; set; } = true;
    public string? Message { get; set; }
    public T? Data { get; set; }
    public int Count { get; set; }
}
//