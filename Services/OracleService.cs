using Oracle.ManagedDataAccess.Client;
using FruitAPI.Models;
using System.Data;

namespace FruitAPI.Services;

public class OracleService
{
    private readonly string _connectionString;
    private readonly ILogger<OracleService> _logger;

    public OracleService(IConfiguration configuration, ILogger<OracleService> logger)
    {
        _connectionString = configuration.GetConnectionString("fruit_db") 
            ?? throw new Exception("Oracle connection string not found");
        _logger = logger;
    }

    private OracleConnection GetConnection()
    {
        var conn = new OracleConnection(_connectionString);
        conn.Open();
        return conn;
    }

    // ============================================
    // GET ALL FRUITS WITH STOCK
    // ============================================
    public async Task<List<Fruit>> GetAllFruits()
    {
        var fruits = new List<Fruit>();
        using var conn = GetConnection();
        
        // Direct SQL query matching your table structure
        string sql = @"
            SELECT 
                F.FRUIT_ID,
                F.NAME,
                F.TYPE,
                F.PRICE,
                NVL(I.STOCK, 0) AS STOCK
            FROM FRUITS F
            LEFT JOIN INVENTORY I ON F.FRUIT_ID = I.FRUIT_ID
            ORDER BY F.NAME";
        
        using var cmd = new OracleCommand(sql, conn);
        using var reader = await cmd.ExecuteReaderAsync();
        
        while (await reader.ReadAsync())
        {
            fruits.Add(new Fruit
            {
                FruitId = reader.GetInt32(0),
                Name = reader.GetString(1),
                Type = reader.GetString(2),
                Price = reader.GetDecimal(3),
                Stock = reader.GetInt32(4)
            });
        }
        return fruits;
    }

    // ============================================
    // GET FRUIT BY ID
    // ============================================
    public async Task<Fruit?> GetFruitById(int id)
    {
        using var conn = GetConnection();
        
        string sql = @"
            SELECT 
                F.FRUIT_ID,
                F.NAME,
                F.TYPE,
                F.PRICE,
                NVL(I.STOCK, 0) AS STOCK
            FROM FRUITS F
            LEFT JOIN INVENTORY I ON F.FRUIT_ID = I.FRUIT_ID
            WHERE F.FRUIT_ID = :id";
        
        using var cmd = new OracleCommand(sql, conn);
        cmd.Parameters.Add("id", id);
        
        using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new Fruit
            {
                FruitId = reader.GetInt32(0),
                Name = reader.GetString(1),
                Type = reader.GetString(2),
                Price = reader.GetDecimal(3),
                Stock = reader.GetInt32(4)
            };
        }
        return null;
    }

    // ============================================
    // ADD NEW FRUIT
    // ============================================
    public async Task AddFruit(AddFruitRequest request)
    {
        using var conn = GetConnection();
        using var transaction = conn.BeginTransaction();
        
        try
        {
            // Get next FRUIT_ID
            string getIdSql = "SELECT NVL(MAX(FRUIT_ID), 0) + 1 FROM FRUITS";
            using var getIdCmd = new OracleCommand(getIdSql, conn);
            int nextId = Convert.ToInt32(await getIdCmd.ExecuteScalarAsync());
            
            // Insert into FRUITS
            string fruitSql = @"INSERT INTO FRUITS (FRUIT_ID, NAME, TYPE, PRICE) 
                                VALUES (:id, :name, :type, :price)";
            using var fruitCmd = new OracleCommand(fruitSql, conn);
            fruitCmd.Parameters.Add("id", nextId);
            fruitCmd.Parameters.Add("name", request.Name);
            fruitCmd.Parameters.Add("type", request.Type);
            fruitCmd.Parameters.Add("price", request.Price);
            await fruitCmd.ExecuteNonQueryAsync();
            
            // Get next INV_ID
            string getInvIdSql = "SELECT NVL(MAX(INV_ID), 0) + 1 FROM INVENTORY";
            using var getInvIdCmd = new OracleCommand(getInvIdSql, conn);
            int nextInvId = Convert.ToInt32(await getInvIdCmd.ExecuteScalarAsync());
            
            // Insert into INVENTORY
            string invSql = @"INSERT INTO INVENTORY (INV_ID, FRUIT_ID, STOCK, LAST_UPDATED) 
                              VALUES (:invId, :fruitId, :stock, SYSDATE)";
            using var invCmd = new OracleCommand(invSql, conn);
            invCmd.Parameters.Add("invId", nextInvId);
            invCmd.Parameters.Add("fruitId", nextId);
            invCmd.Parameters.Add("stock", request.Stock);
            await invCmd.ExecuteNonQueryAsync();
            
            transaction.Commit();
            _logger.LogInformation("Fruit added successfully: {Name} with ID {Id}", request.Name, nextId);
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            _logger.LogError(ex, "Error adding fruit: {Name}", request.Name);
            throw;
        }
    }

    // ============================================
    // UPDATE FRUIT
    // ============================================
    public async Task UpdateFruit(int id, UpdateFruitRequest request)
    {
        using var conn = GetConnection();
        
        string sql = @"UPDATE FRUITS 
                        SET NAME = :name, TYPE = :type, PRICE = :price 
                        WHERE FRUIT_ID = :id";
        
        using var cmd = new OracleCommand(sql, conn);
        cmd.Parameters.Add("name", request.Name);
        cmd.Parameters.Add("type", request.Type);
        cmd.Parameters.Add("price", request.Price);
        cmd.Parameters.Add("id", id);
        
        int rowsAffected = await cmd.ExecuteNonQueryAsync();
        
        if (rowsAffected == 0)
        {
            throw new Exception($"Fruit with ID {id} not found");
        }
        
        _logger.LogInformation("Fruit updated successfully: ID {Id}", id);
    }

    // ============================================
    // UPDATE STOCK (ADD or REMOVE)
    // ============================================
    public async Task UpdateStock(int id, UpdateStockRequest request)
    {
        using var conn = GetConnection();
        
        if (request.Operation.ToUpper() == "ADD")
        {
            string sql = @"UPDATE INVENTORY 
                           SET STOCK = STOCK + :qty, LAST_UPDATED = SYSDATE 
                           WHERE FRUIT_ID = :id";
            using var cmd = new OracleCommand(sql, conn);
            cmd.Parameters.Add("qty", request.Quantity);
            cmd.Parameters.Add("id", id);
            int rowsAffected = await cmd.ExecuteNonQueryAsync();
            
            if (rowsAffected == 0)
            {
                throw new Exception($"Inventory for Fruit ID {id} not found");
            }
            
            _logger.LogInformation("Added {Qty} stock to Fruit ID {Id}", request.Quantity, id);
        }
        else if (request.Operation.ToUpper() == "REMOVE")
        {
            // First check current stock
            string checkSql = "SELECT STOCK FROM INVENTORY WHERE FRUIT_ID = :id";
            using var checkCmd = new OracleCommand(checkSql, conn);
            checkCmd.Parameters.Add("id", id);
            var currentStock = await checkCmd.ExecuteScalarAsync();
            
            if (currentStock == null)
            {
                throw new Exception($"Inventory for Fruit ID {id} not found");
            }
            
            int stock = Convert.ToInt32(currentStock);
            if (stock < request.Quantity)
            {
                throw new Exception($"Insufficient stock. Available: {stock}, Requested: {request.Quantity}");
            }
            
            string sql = @"UPDATE INVENTORY 
                           SET STOCK = STOCK - :qty, LAST_UPDATED = SYSDATE 
                           WHERE FRUIT_ID = :id AND STOCK >= :qty";
            using var cmd = new OracleCommand(sql, conn);
            cmd.Parameters.Add("qty", request.Quantity);
            cmd.Parameters.Add("id", id);
            await cmd.ExecuteNonQueryAsync();
            
            _logger.LogInformation("Removed {Qty} stock from Fruit ID {Id}", request.Quantity, id);
        }
        else
        {
            throw new Exception("Operation must be 'ADD' or 'REMOVE'");
        }
    }
}
///