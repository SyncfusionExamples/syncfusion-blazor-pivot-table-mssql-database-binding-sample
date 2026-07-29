using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Syncfusion.Blazor;
using Syncfusion.Blazor.Data;

namespace PivotTableMsSQL.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrderController : ControllerBase
    {
        private readonly string ConnectionString;

        public OrderController(IConfiguration configuration)
        {
            ConnectionString = configuration.GetConnectionString("SQLServer")
                ?? throw new InvalidOperationException(
                    "The SQL Server connection string is not configured.");
        }

        [HttpPost]
        public object Post([FromBody] DataManagerRequest request)
        {
            _ = request;

            List<Order> dataSource = GetOrderData();

            return new
            {
                result = dataSource,
                count = dataSource.Count
            };
        }

        private List<Order> GetOrderData()
        {
            const string query =
                @"SELECT OrderID, CustomerName, EmployeeID, ShipCity, Freight
                  FROM Orders
                  ORDER BY OrderID";

            using SqlConnection connection = new(ConnectionString);
            connection.Open();

            using SqlCommand command = new(query, connection);
            using SqlDataAdapter adapter = new(command);

            DataTable dataTable = new();
            adapter.Fill(dataTable);

            return (from DataRow row in dataTable.Rows
                    select new Order
                    {
                        OrderID = Convert.ToInt32(row["OrderID"]),
                        CustomerName = row["CustomerName"]?.ToString(),
                        EmployeeID = Convert.ToInt32(row["EmployeeID"]),
                        ShipCity = row.IsNull("ShipCity") ? null : row["ShipCity"].ToString(),
                        Freight = row.IsNull("Freight") ? null : Convert.ToDecimal(row["Freight"])
                    }).ToList();
        }

        [HttpPost("Insert")]
        public IActionResult Insert([FromBody] CRUDModel<Order> value)
        {
            if (value.Value is not Order order || string.IsNullOrWhiteSpace(order.CustomerName) 
                || !order.EmployeeID.HasValue)
            {
                return BadRequest(
                    "CustomerName and EmployeeID are required.");
            }

            const string query =
                @"INSERT INTO Orders (CustomerName, Freight, ShipCity, EmployeeID)
                  VALUES (@CustomerName, @Freight, @ShipCity, @EmployeeID)";

            using SqlConnection connection = new(ConnectionString);
            connection.Open();

            using SqlCommand command = new(query, connection);

            command.Parameters.AddWithValue("@CustomerName", order.CustomerName);

            command.Parameters.AddWithValue("@Freight", order.Freight.HasValue ? order.Freight.Value : DBNull.Value);

            command.Parameters.AddWithValue("@ShipCity", order.ShipCity ?? (object)DBNull.Value);

            command.Parameters.AddWithValue("@EmployeeID", order.EmployeeID.Value);

            command.ExecuteNonQuery();

            return Ok(order);
        }

        [HttpPost("Update")]
        public IActionResult Update([FromBody] CRUDModel<Order> value)
        {
            if (value.Value is not Order order || !order.OrderID.HasValue
                || string.IsNullOrWhiteSpace(order.CustomerName) || !order.EmployeeID.HasValue)
            {
                return BadRequest("OrderID, CustomerName and EmployeeID are required.");
            }

            const string query =
                @"UPDATE Orders
                  SET CustomerName = @CustomerName,
                      Freight      = @Freight,
                      EmployeeID   = @EmployeeID,
                      ShipCity     = @ShipCity
                  WHERE OrderID    = @OrderID";

            using SqlConnection connection = new(ConnectionString);
            connection.Open();

            using SqlCommand command = new(query, connection);

            command.Parameters.AddWithValue("@CustomerName", order.CustomerName);

            command.Parameters.AddWithValue("@Freight", order.Freight.HasValue ? order.Freight.Value : DBNull.Value);

            command.Parameters.AddWithValue("@EmployeeID", order.EmployeeID.Value);

            command.Parameters.AddWithValue("@ShipCity", order.ShipCity ?? (object)DBNull.Value);

            command.Parameters.AddWithValue("@OrderID",order.OrderID.Value);

            return command.ExecuteNonQuery() == 0 ? NotFound() : Ok(order);
        }

        [HttpPost("Delete")]
        public IActionResult Delete([FromBody] CRUDModel<Order> value)
        {
            if (!int.TryParse(value.Key?.ToString(), out int orderId))
            {
                return BadRequest("A numeric order key is required.");
            }

            const string query =
                @"DELETE FROM Orders
                  WHERE OrderID = @OrderID";

            using SqlConnection connection = new(ConnectionString);
            connection.Open();

            using SqlCommand command = new(query, connection);

            command.Parameters.AddWithValue("@OrderID", orderId);

            return command.ExecuteNonQuery() == 0
                ? NotFound()
                : NoContent();
        }

        public class Order
        {
            [Key]
            public int? OrderID { get; set; }

            public string? CustomerName { get; set; }

            public int? EmployeeID { get; set; }

            public decimal? Freight { get; set; }

            public string? ShipCity { get; set; }
        }

        public class CRUDModel<T> where T : class
        {
            [JsonPropertyName("action")]
            public string? Action { get; set; }

            [JsonPropertyName("keyColumn")]
            public string? KeyColumn { get; set; }

            [JsonPropertyName("key")]
            public object? Key { get; set; }

            [JsonPropertyName("value")]
            public T? Value { get; set; }

            [JsonPropertyName("added")]
            public List<T>? Added { get; set; }

            [JsonPropertyName("changed")]
            public List<T>? Changed { get; set; }

            [JsonPropertyName("deleted")]
            public List<T>? Deleted { get; set; }

            [JsonPropertyName("params")]
            public IDictionary<string, object>? Params { get; set; }
        }
    }
}