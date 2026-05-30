using Npgsql;
using System.Data;
using System;

namespace EcommerceTests.Helpers
{
    public class DatabaseHelper
    {
        private NpgsqlConnection _connection;
        private readonly string _connectionString;

        public DatabaseHelper(string host, int port, string database, string username, string password)
        {
            if (string.IsNullOrEmpty(host)) throw new ArgumentNullException(nameof(host));
            _connectionString = new NpgsqlConnectionStringBuilder
            {
                Host = host,
                Port = port,
                Database = database,
                Username = username,
                Password = password,
                SslMode = SslMode.Disable,
                Pooling = false
            }.ToString();
        }

        public void Connect()
        {
            if (_connection == null)
            {
                _connection = new NpgsqlConnection(_connectionString);
            }
            if (_connection.State != ConnectionState.Open)
            {
                _connection.Open();
            }
        }

        public void Disconnect()
        {
            if (_connection != null && _connection.State != ConnectionState.Closed)
            {
                _connection.Close();
                _connection.Dispose();
                _connection = null;
            }
        }

        public Order GetOrderById(string orderId)
        {
            using var cmd = _connection.CreateCommand();
            cmd.CommandText = @"SELECT order_id, customer_email, original_amount, discount_amount, final_amount, promotion_code, status, created_at FROM orders WHERE order_id = @id LIMIT 1";
            cmd.Parameters.AddWithValue("@id", orderId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            return new Order
            {
                OrderId = r.GetString(0),
                CustomerEmail = r.IsDBNull(1) ? null : r.GetString(1),
                OriginalAmount = r.GetDecimal(2),
                DiscountAmount = r.GetDecimal(3),
                FinalAmount = r.GetDecimal(4),
                PromotionCode = r.IsDBNull(5) ? null : r.GetString(5),
                Status = r.IsDBNull(6) ? null : r.GetString(6),
                CreatedAt = r.GetDateTime(7)
            };
        }

        public AuditLog GetAuditLogByOrderId(string orderId)
        {
            using var cmd = _connection.CreateCommand();
            cmd.CommandText = @"SELECT audit_id, promotion_id, order_id, discount_applied, used_at FROM audit_log WHERE order_id = @id LIMIT 1";
            cmd.Parameters.AddWithValue("@id", orderId);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            return new AuditLog
            {
                AuditId = r.GetInt32(0),
                PromotionId = r.IsDBNull(1) ? null : r.GetString(1),
                OrderId = r.IsDBNull(2) ? null : r.GetString(2),
                DiscountApplied = r.GetDecimal(3),
                UsedAt = r.GetDateTime(4)
            };
        }

        public void DeleteOrder(string orderId)
        {
            using var tx = _connection.BeginTransaction();
            using var delAudit = _connection.CreateCommand();
            delAudit.Transaction = tx;
            delAudit.CommandText = "DELETE FROM audit_log WHERE order_id = @id";
            delAudit.Parameters.AddWithValue("@id", orderId);
            delAudit.ExecuteNonQuery();

            using var delOrder = _connection.CreateCommand();
            delOrder.Transaction = tx;
            delOrder.CommandText = "DELETE FROM orders WHERE order_id = @id";
            delOrder.Parameters.AddWithValue("@id", orderId);
            delOrder.ExecuteNonQuery();
            tx.Commit();
        }

        public bool VerifyOrderTotals(string orderId, decimal expectedOriginal,
            decimal expectedDiscount, decimal expectedFinal)
        {
            var order = GetOrderById(orderId);
            if (order == null) return false;
            return order.OriginalAmount == expectedOriginal
                && order.DiscountAmount == expectedDiscount
                && order.FinalAmount == expectedFinal;
        }
    }

    public class Order
    {
        public string OrderId { get; set; }
        public string CustomerEmail { get; set; }
        public decimal OriginalAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalAmount { get; set; }
        public string PromotionCode { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class AuditLog
    {
        public int AuditId { get; set; }
        public string PromotionId { get; set; }
        public string OrderId { get; set; }
        public decimal DiscountApplied { get; set; }
        public DateTime UsedAt { get; set; }
    }
}
