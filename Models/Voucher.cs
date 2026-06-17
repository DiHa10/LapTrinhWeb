using System;
using System.ComponentModel.DataAnnotations;

namespace AspNetMvcApp.Models;

public class Voucher
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(50)]
    public string Code { get; set; } = string.Empty;

    [Range(0, 100)]
    public int DiscountPercentage { get; set; }

    public DateTime ExpiryDate { get; set; }

    public bool IsActive { get; set; } = true;
}
