using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AspNetMvcApp.Models;
using AspNetMvcApp.Helpers;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace AspNetMvcApp.Controllers;

public class CartController : Controller
{
    private readonly AppDbContext _context;

    public CartController(AppDbContext context)
    {
        _context = context;
    }

    private string? GetUserId()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }
        return null;
    }

    private async Task<List<CartItem>> GetCartAsync()
    {
        var userId = GetUserId();
        if (userId != null)
        {
            return await _context.CartItems
                .Where(c => c.UserId == userId)
                .ToListAsync();
        }
        return HttpContext.Session.GetObjectFromJson<List<CartItem>>("Cart") ?? new List<CartItem>();
    }

    // GET: /Cart
    public async Task<IActionResult> Index()
    {
        var cart = await GetCartAsync();
        ViewBag.CartTotal = cart.Sum(item => item.TotalPrice);
        return View(cart);
    }

    // GET: /Cart/Checkout
    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var cart = await GetCartAsync();
        if (!cart.Any())
        {
            TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.CartTotal = cart.Sum(item => item.TotalPrice);
        return View(cart);
    }

    // POST: /Cart/Checkout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(string customerName, string phone, string address, string? voucherCode)
    {
        var cart = await GetCartAsync();
        if (!cart.Any())
        {
            TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(customerName) || string.IsNullOrWhiteSpace(phone) || string.IsNullOrWhiteSpace(address))
        {
            ModelState.AddModelError(string.Empty, "Vui lòng nhập đầy đủ thông tin giao hàng.");
            ViewBag.CartTotal = cart.Sum(item => item.TotalPrice);
            return View(cart);
        }

        decimal originalTotal = cart.Sum(item => item.TotalPrice);
        decimal discountAmount = 0m;
        string? appliedVoucher = null;

        if (!string.IsNullOrWhiteSpace(voucherCode))
        {
            var code = voucherCode.Trim().ToUpper();
            var voucher = await _context.Vouchers.FirstOrDefaultAsync(v => v.Code == code && v.IsActive);
            if (voucher != null && voucher.ExpiryDate >= DateTime.UtcNow)
            {
                discountAmount = (originalTotal * voucher.DiscountPercentage) / 100m;
                appliedVoucher = voucher.Code;
            }
        }

        // Create new Order
        var userId = GetUserId();
        var order = new Order
        {
            UserId = userId,
            CustomerName = customerName.Trim(),
            Phone = phone.Trim(),
            Address = address.Trim(),
            OrderDate = DateTime.Now,
            TotalAmount = originalTotal - discountAmount,
            Status = "Pending",
            VoucherCode = appliedVoucher,
            DiscountAmount = discountAmount
        };

        _context.Orders.Add(order);
        await _context.SaveChangesAsync(); // Generates order.Id

        // Add OrderDetails
        foreach (var item in cart)
        {
            var detail = new OrderDetail
            {
                OrderId = order.Id,
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                Price = item.Price
            };
            _context.OrderDetails.Add(detail);
        }

        await _context.SaveChangesAsync();

        // Xóa giỏ hàng sau khi đặt hàng thành công
        if (userId != null)
        {
            var dbCartItems = await _context.CartItems.Where(c => c.UserId == userId).ToListAsync();
            _context.CartItems.RemoveRange(dbCartItems);
            await _context.SaveChangesAsync();
        }
        HttpContext.Session.Remove("Cart");

        return RedirectToAction(nameof(CheckoutSuccess), new { id = order.Id });
    }

    // GET: /Cart/CheckoutSuccess/{id}
    [HttpGet]
    public async Task<IActionResult> CheckoutSuccess(int id)
    {
        var order = await _context.Orders
            .Include(o => o.OrderDetails)
            .ThenInclude(od => od.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            return NotFound();
        }

        return View(order);
    }

    // GET: /Cart/Invoice/{id}
    [HttpGet]
    public async Task<IActionResult> Invoice(int id)
    {
        var order = await _context.Orders
            .Include(o => o.OrderDetails)
            .ThenInclude(od => od.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
        {
            return NotFound();
        }

        var userId = GetUserId();
        bool isAdminOrEmployee = User.IsInRole("Admin") || User.IsInRole("Employee");
        if (!isAdminOrEmployee && order.UserId != userId)
        {
            return Forbid();
        }

        return View(order);
    }


}
