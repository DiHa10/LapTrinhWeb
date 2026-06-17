using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AspNetMvcApp.Models;

public class CartItem
{
    [Key]
    public int Id { get; set; }

    // Liên kết với user (nullable cho khách chưa đăng nhập dùng session)
    public string? UserId { get; set; }

    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Quantity { get; set; }

    [NotMapped]
    public decimal TotalPrice => Price * Quantity;
}
