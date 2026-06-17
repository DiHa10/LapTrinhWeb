using System;
using System.Collections.Generic;

namespace AspNetMvcApp.Models;

public class Order
{
    public int Id { get; set; }
    public string? UserId { get; set; } // Nullable for guest checkouts
    public string CustomerName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Pending"; // Pending, Processing, Shipped, Cancelled
    public string? VoucherCode { get; set; }
    public decimal DiscountAmount { get; set; }

    // Navigation property
    public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
}
