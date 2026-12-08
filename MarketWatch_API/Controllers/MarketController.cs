using Microsoft.AspNetCore.Mvc;
using MarketWatch_API.Data;
using MarketWatch_API.Models;

namespace MarketWatch_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MarketController : ControllerBase
    {
        private readonly DatabaseService _db;

        public MarketController(DatabaseService db)
        {
            _db = db;
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginSubmit dto)
        {
            using var conn = _db.GetConnection();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT UserId, FullName, Role 
                FROM Users 
                WHERE (Email = @username OR FullName = @username) 
                  AND Password = @password";
            cmd.Parameters.AddWithValue("@username", dto.Username);
            cmd.Parameters.AddWithValue("@password", dto.Password);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return Ok(new
                {
                    UserId = reader.GetInt32(0),
                    FullName = reader.GetString(1),
                    Role = reader.GetString(2)
                });
            }

            return Unauthorized("Invalid username or password.");
        }

        [HttpGet("approved-prices")]
        public IActionResult GetApprovedPrices()
        {
            var list = new List<object>();
            using var conn = _db.GetConnection();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT p.ProductName, c.CategoryName, pr.Price, s.StallName, s.StallNumber
                FROM PriceRecords pr
                JOIN Stalls s ON pr.StallId = s.StallId
                JOIN Products p ON pr.ProductId = p.ProductId
                JOIN Categories c ON p.CategoryId = c.CategoryId
                WHERE pr.Status = 'Approved'
                ORDER BY pr.Price ASC";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new
                {
                    Name = reader.GetString(0),
                    Category = reader.GetString(1),
                    Price = reader.GetDecimal(2),
                    Stall = $"{reader.GetString(3)} {reader.GetString(4)}"
                });
            }
            return Ok(list);
        }

        [HttpGet("weekly-best")]
        public IActionResult GetWeeklyBest()
        {
            var list = new List<object>();
            using var conn = _db.GetConnection();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT p.ProductName, MIN(pr.Price)
                FROM PriceRecords pr
                JOIN Products p ON pr.ProductId = p.ProductId
                WHERE pr.Status = 'Approved'
                  AND pr.DateSubmitted >= @since
                GROUP BY p.ProductId
                ORDER BY MIN(pr.Price) ASC
                LIMIT 5";
            cmd.Parameters.AddWithValue("@since", DateTime.Now.AddDays(-7).ToString("yyyy-MM-dd"));

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new
                {
                    Name = reader.GetString(0),
                    Price = reader.GetDecimal(1)
                });
            }
            return Ok(list);
        }

        [HttpGet("stalls")]
        public IActionResult GetStalls()
        {
            var list = new List<object>();
            using var conn = _db.GetConnection();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT StallName, StallNumber FROM Stalls";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new
                {
                    Name = reader.GetString(0),
                    Num = reader.GetString(1)
                });
            }
            return Ok(list);
        }

        [HttpGet("products")]
        public IActionResult GetProducts()
        {
            var list = new List<object>();
            using var conn = _db.GetConnection();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT p.ProductId, p.ProductName, c.CategoryName, p.PriceCeiling, p.ImageUrl
                FROM Products p
                JOIN Categories c ON p.CategoryId = c.CategoryId
                WHERE p.PriceCeiling > 0";

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new
                {
                    ProductId = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Category = reader.GetString(2),
                    PriceCeiling = reader.GetDecimal(3),
                    ImageUrl = reader.GetString(4)
                });
            }
            return Ok(list);
        }

        [HttpPost("admin/add-ceiling")]
        public IActionResult AddPriceCeiling([FromBody] AdminAddCeiling dto)
        {
            using var conn = _db.GetConnection();

            string catName = dto.Category == "Vegetable" ? "Vegetables" : dto.Category;

            var catCmd = conn.CreateCommand();
            catCmd.CommandText = "SELECT CategoryId FROM Categories WHERE CategoryName = @cat";
            catCmd.Parameters.AddWithValue("@cat", catName);
            var catResult = catCmd.ExecuteScalar();

            int categoryId;
            if (catResult != null)
            {
                categoryId = Convert.ToInt32(catResult);
            }
            else
            {
                var insertCat = conn.CreateCommand();
                insertCat.CommandText = "INSERT INTO Categories (CategoryName) VALUES (@cat); SELECT last_insert_rowid();";
                insertCat.Parameters.AddWithValue("@cat", catName);
                categoryId = Convert.ToInt32(insertCat.ExecuteScalar());
            }

            var prodCmd = conn.CreateCommand();
            prodCmd.CommandText = "SELECT ProductId FROM Products WHERE ProductName = @name";
            prodCmd.Parameters.AddWithValue("@name", dto.ProductName);
            var prodResult = prodCmd.ExecuteScalar();

            if (prodResult != null)
            {
                var updateCmd = conn.CreateCommand();
                updateCmd.CommandText = @"
                    UPDATE Products 
                    SET PriceCeiling = @ceiling, CategoryId = @catId 
                    WHERE ProductId = @id";
                updateCmd.Parameters.AddWithValue("@ceiling", dto.PriceCeiling);
                updateCmd.Parameters.AddWithValue("@catId", categoryId);
                updateCmd.Parameters.AddWithValue("@id", Convert.ToInt32(prodResult));
                updateCmd.ExecuteNonQuery();
            }
            else
            {
                var insertProd = conn.CreateCommand();
                insertProd.CommandText = @"
                    INSERT INTO Products (CategoryId, ProductName, Unit, PriceCeiling, ImageUrl) 
                    VALUES (@catId, @name, 'per kg', @ceiling, 'images/default-product.png')";
                insertProd.Parameters.AddWithValue("@catId", categoryId);
                insertProd.Parameters.AddWithValue("@name", dto.ProductName);
                insertProd.Parameters.AddWithValue("@ceiling", dto.PriceCeiling);
                insertProd.ExecuteNonQuery();
            }

            return Ok();
        }

        [HttpPut("products/{id}/ceiling")]
        public IActionResult UpdateCeiling(int id, [FromBody] decimal newCeiling)
        {
            using var conn = _db.GetConnection();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Products SET PriceCeiling = @ceiling WHERE ProductId = @id";
            cmd.Parameters.AddWithValue("@ceiling", newCeiling);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            return Ok();
        }

        [HttpDelete("products/{id}")]
        public IActionResult DeleteProduct(int id)
        {
            using var conn = _db.GetConnection();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE Products SET PriceCeiling = 0 WHERE ProductId = @id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            return Ok();
        }


        [HttpGet("vendor/{stallId}")]
        public IActionResult GetVendorSubmissions(int stallId)
        {
            var list = new List<object>();
            using var conn = _db.GetConnection();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT pr.PriceRecordId, p.ProductName, c.CategoryName, pr.Price, pr.Status, p.ImageUrl
                FROM PriceRecords pr
                JOIN Products p ON pr.ProductId = p.ProductId
                JOIN Categories c ON p.CategoryId = c.CategoryId
                WHERE pr.StallId = @stallId
                ORDER BY pr.PriceRecordId DESC";
            cmd.Parameters.AddWithValue("@stallId", stallId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new
                {
                    PriceRecordId = reader.GetInt32(0),
                    ProductName = reader.GetString(1),
                    Category = reader.GetString(2),
                    Price = reader.GetDecimal(3),
                    Status = reader.GetString(4) == "Approved" ? "Approved" : "Pending",
                    ImageUrl = reader.GetString(5)
                });
            }
            return Ok(list);
        }

        [HttpPost("vendor/submit")]
        public IActionResult VendorSubmitProduct([FromBody] VendorSubmit dto)
        {
            using var conn = _db.GetConnection();

            string catName = dto.Category == "Vegetable" ? "Vegetables" : dto.Category;

            var catCmd = conn.CreateCommand();
            catCmd.CommandText = "SELECT CategoryId FROM Categories WHERE CategoryName = @cat";
            catCmd.Parameters.AddWithValue("@cat", catName);
            var catResult = catCmd.ExecuteScalar();

            int categoryId;
            if (catResult != null)
            {
                categoryId = Convert.ToInt32(catResult);
            }
            else
            {
                var insertCat = conn.CreateCommand();
                insertCat.CommandText = "INSERT INTO Categories (CategoryName) VALUES (@cat); SELECT last_insert_rowid();";
                insertCat.Parameters.AddWithValue("@cat", catName);
                categoryId = Convert.ToInt32(insertCat.ExecuteScalar());
            }

            int stallId = dto.StallId;

            var prodCmd = conn.CreateCommand();
            prodCmd.CommandText = "SELECT ProductId FROM Products WHERE ProductName = @name";
            prodCmd.Parameters.AddWithValue("@name", dto.ProductName);
            var prodResult = prodCmd.ExecuteScalar();
            int productId;
            if (prodResult != null)
            {
                productId = Convert.ToInt32(prodResult);
            }
            else
            {
                var insertProd = conn.CreateCommand();
                insertProd.CommandText = @"
                    INSERT INTO Products (CategoryId, ProductName, Unit, PriceCeiling, ImageUrl)
                    VALUES (@catId, @name, 'per kg', 0, 'images/default-product.png');
                    SELECT last_insert_rowid();";
                insertProd.Parameters.AddWithValue("@catId", categoryId);
                insertProd.Parameters.AddWithValue("@name", dto.ProductName);
                productId = Convert.ToInt32(insertProd.ExecuteScalar());
            }
            var priceCmd = conn.CreateCommand();
            priceCmd.CommandText = @"
                    INSERT INTO PriceRecords (StallId, ProductId, Price, Status, DateSubmitted)
                    VALUES (@stallId, @prodId, @price, 'PendingStaff', @date)";
            priceCmd.Parameters.AddWithValue("@stallId", stallId);
            priceCmd.Parameters.AddWithValue("@prodId", productId);
            priceCmd.Parameters.AddWithValue("@price", dto.Price);
            priceCmd.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd"));
            priceCmd.ExecuteNonQuery();
            return Ok();
        }
        [HttpGet("approvals")]
        public IActionResult GetApprovals([FromQuery] bool isAdmin)
        {
            var pending = new List<object>();
            var history = new List<object>();
            using var conn = _db.GetConnection();
            string targetStatus = isAdmin ? "PendingAdmin" : "PendingStaff";
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                    SELECT pr.PriceRecordId, p.ProductName, c.CategoryName, pr.Price, p.PriceCeiling, p.ImageUrl
                    FROM PriceRecords pr
                    JOIN Products p ON pr.ProductId = p.ProductId
                    JOIN Categories c ON p.CategoryId = c.CategoryId
                    WHERE pr.Status = @status";
            cmd.Parameters.AddWithValue("@status", targetStatus);
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    pending.Add(new
                    {
                        PriceRecordId = reader.GetInt32(0),
                        ProductName = reader.GetString(1),
                        Category = reader.GetString(2),
                        VendorPrice = reader.GetDecimal(3),
                        PriceCeiling = reader.GetDecimal(4),
                        AdminStatus = "Approve",
                        ImageUrl = reader.GetString(5)
                    });
                }
            }
            var histCmd = conn.CreateCommand();
            histCmd.CommandText = @"
                SELECT p.ProductName, c.CategoryName, pr.Price, pr.Status
                FROM PriceRecords pr
                JOIN Products p ON pr.ProductId = p.ProductId
                JOIN Categories c ON p.CategoryId = c.CategoryId
                ORDER BY pr.PriceRecordId DESC";
            using (var reader = histCmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    string rawStatus = reader.GetString(3);
                    history.Add(new
                    {
                        ProductName = reader.GetString(0),
                        Category = reader.GetString(1),
                        Price = reader.GetDecimal(2),
                        Status = rawStatus == "Approved" ? "Approved" : "Pending"
                    });
                }
            }
            return Ok(new { Pending = pending, History = history });
        }
        [HttpPut("approvals/{id}")]
        public IActionResult ApprovePriceRecord(int id, [FromQuery] bool isAdmin)
        {
            using var conn = _db.GetConnection();
            var cmd = conn.CreateCommand();
            cmd.CommandText = isAdmin
            ? "UPDATE PriceRecords SET Status = 'Approved' WHERE PriceRecordId = @id"
            : "UPDATE PriceRecords SET Status = 'PendingAdmin' WHERE PriceRecordId = @id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            return Ok();
        }
        [HttpPost("reports")]
        public IActionResult CreateReport([FromBody] ReportSubmit dto)
        {
            using var conn = _db.GetConnection();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO PriceReports (ProductName, StallName, DisplayedPrice, ObservedPrice, DateObserved, TimeObserved, ReportType, Evidence, Status)
                VALUES (@prod, @stall, @disp, @obs, @date, @time, @type, @ev, 'Open')";
            cmd.Parameters.AddWithValue("@prod", dto.ProductName);
            cmd.Parameters.AddWithValue("@stall", dto.StallName);
            cmd.Parameters.AddWithValue("@disp", dto.DisplayedPrice);
            cmd.Parameters.AddWithValue("@obs", dto.ObservedPrice);
            cmd.Parameters.AddWithValue("@date", dto.DateObserved ?? "");
            cmd.Parameters.AddWithValue("@time", dto.TimeObserved ?? "");
            cmd.Parameters.AddWithValue("@type", dto.ReportType);
            cmd.Parameters.AddWithValue("@ev", dto.Evidence ?? "No attachment");
            cmd.ExecuteNonQuery();
            return Ok();
        }
        [HttpGet("reports")]
        public IActionResult GetReports()
        {
            var active = new List<object>();
            var history = new List<object>();
            using var conn = _db.GetConnection();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT ReportId, ProductName, StallName, Evidence, ReportType, Status FROM PriceReports ORDER BY ReportId DESC";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var item = new
                {
                    ReportId = reader.GetInt32(0),
                    ProductName = reader.GetString(1),
                    Stall = reader.GetString(2),
                    Evidence = reader.GetString(3),
                    Category = reader.GetString(4),
                    Status = reader.GetString(5)
                };
                if (item.Status == "Open")
                    active.Add(item);
                else
                    history.Add(item);
            }
            return Ok(new { Active = active, History = history });
        }
        [HttpPut("reports/{id}/resolve")]
        public IActionResult ResolveReport(int id)
        {
            using var conn = _db.GetConnection();
            var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE PriceReports SET Status = 'Resolved' WHERE ReportId = @id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            return Ok();
        }
    }
}