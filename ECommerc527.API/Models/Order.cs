using System.ComponentModel.DataAnnotations.Schema;

namespace ECommerc527.API.Models
{
    public enum OrderStauts
    {
        Pending,
        InProgress,
        Shipped,
        Delivered,
        Canceled
    }
    public enum PaymentMethod
    {
        Cash,
        Card
    }
    public class Order
    {
        public int Id { get; set; }
        public decimal TotalPrice { get; set; }
        public string ApplicationUserId { get; set; }
        [ForeignKey(nameof(ApplicationUserId))]
        public ApplicationUser ApplicationUser { get; set; }
        public DateTime CreateAt { get; set; } = DateTime.UtcNow;
        public OrderStauts OrderStauts { get; set; } = OrderStauts.Pending;
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Card;
        public string SeesionId { get; set; }
        public string TransactionId { get; set; }

    }
}
