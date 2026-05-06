using MongoDB.Bson.Serialization.Attributes;

namespace OrderProcessingService.Domain.Models
{
    public sealed class OrderItem
    {
        [BsonElement("productId")]
        public string ProductId { get; set; } = string.Empty;

        [BsonElement("productName")]
        public string ProductName { get; set; } = string.Empty;

        [BsonElement("quantity")]
        public int Quantity { get; set; }

        [BsonElement("unitPrice")]
        public decimal UnitPrice { get; set; }

        [BsonElement("subtotal")]
        public decimal Subtotal => Quantity * UnitPrice;
    }
}
