using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AspNetMvcApp.Models;
using AspNetMvcApp.Helpers;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace AspNetMvcApp.Controllers
{
    [ApiController]
    [Route("api/cart")]
    public class CartApiController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CartApiController(AppDbContext context)
        {
            _context = context;
        }

        // ===== HELPER: Lấy UserId nếu đã đăng nhập =====
        private string? GetUserId()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            }
            return null;
        }

        // ===== HELPER: Lấy giỏ hàng (DB nếu đăng nhập, Session nếu chưa) =====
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

        // ===== HELPER: Lưu giỏ hàng (DB nếu đăng nhập, Session nếu chưa) =====
        private async Task SaveCartAsync(List<CartItem> cart)
        {
            var userId = GetUserId();
            if (userId != null)
            {
                // Đã lưu trực tiếp qua EF nên chỉ cần SaveChanges
                await _context.SaveChangesAsync();
            }
            else
            {
                HttpContext.Session.SetObjectAsJson("Cart", cart);
            }
        }

        /// <summary>
        /// Lấy toàn bộ sản phẩm trong giỏ hàng và tổng tiền.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult> GetCart()
        {
            var cart = await GetCartAsync();
            var total = cart.Sum(item => item.TotalPrice);
            return Ok(new { items = cart, cartTotal = total, cartCount = cart.Sum(item => item.Quantity) });
        }

        /// <summary>
        /// Lấy tổng số lượng sản phẩm trong giỏ hàng.
        /// </summary>
        [HttpGet("count")]
        public async Task<ActionResult> GetCartCount()
        {
            var cart = await GetCartAsync();
            var totalQuantity = cart.Sum(item => item.Quantity);
            return Ok(new { cartCount = totalQuantity });
        }

        /// <summary>
        /// Thêm sản phẩm vào giỏ hàng.
        /// </summary>
        [HttpPost("add")]
        public async Task<IActionResult> AddToCart([FromBody] CartRequest request)
        {
            if (request == null)
            {
                return BadRequest("Yêu cầu không hợp lệ.");
            }

            var product = await _context.Products.FindAsync(request.ProductId);
            if (product == null)
            {
                return NotFound("Không tìm thấy sản phẩm.");
            }

            var userId = GetUserId();

            if (userId != null)
            {
                // ===== ĐĂNG NHẬP: Lưu vào DB =====
                var cartItem = await _context.CartItems
                    .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == request.ProductId);

                if (cartItem != null)
                {
                    cartItem.Quantity += request.Quantity;
                }
                else
                {
                    _context.CartItems.Add(new CartItem
                    {
                        UserId = userId,
                        ProductId = product.Id,
                        ProductName = product.Name,
                        ImagePath = product.ImagePath,
                        Price = product.Price,
                        Quantity = request.Quantity
                    });
                }
                await _context.SaveChangesAsync();

                var dbCart = await _context.CartItems.Where(c => c.UserId == userId).ToListAsync();
                var totalQuantity = dbCart.Sum(item => item.Quantity);
                var totalAmount = dbCart.Sum(item => item.TotalPrice);
                return Ok(new { success = true, cartCount = totalQuantity, cartTotal = totalAmount });
            }
            else
            {
                // ===== CHƯA ĐĂNG NHẬP: Lưu vào Session =====
                var cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>("Cart") ?? new List<CartItem>();
                var cartItem = cart.FirstOrDefault(item => item.ProductId == request.ProductId);

                if (cartItem != null)
                {
                    cartItem.Quantity += request.Quantity;
                }
                else
                {
                    cart.Add(new CartItem
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        ImagePath = product.ImagePath,
                        Price = product.Price,
                        Quantity = request.Quantity
                    });
                }

                HttpContext.Session.SetObjectAsJson("Cart", cart);
                var totalQuantity = cart.Sum(item => item.Quantity);
                var totalAmount = cart.Sum(item => item.TotalPrice);
                return Ok(new { success = true, cartCount = totalQuantity, cartTotal = totalAmount });
            }
        }

        /// <summary>
        /// Cập nhật số lượng sản phẩm trong giỏ hàng.
        /// </summary>
        [HttpPost("update")]
        public async Task<IActionResult> UpdateQuantity([FromBody] CartRequest request)
        {
            if (request == null)
            {
                return BadRequest("Yêu cầu không hợp lệ.");
            }

            var userId = GetUserId();
            bool removed = false;
            decimal itemTotal = 0;

            if (userId != null)
            {
                // ===== DB =====
                var cartItem = await _context.CartItems
                    .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == request.ProductId);

                if (cartItem != null)
                {
                    if (request.Quantity <= 0)
                    {
                        _context.CartItems.Remove(cartItem);
                        removed = true;
                    }
                    else
                    {
                        cartItem.Quantity = request.Quantity;
                        itemTotal = cartItem.TotalPrice;
                    }
                    await _context.SaveChangesAsync();
                }

                var dbCart = await _context.CartItems.Where(c => c.UserId == userId).ToListAsync();
                var totalQuantity = dbCart.Sum(item => item.Quantity);
                var cartTotal = dbCart.Sum(item => item.TotalPrice);
                return Ok(new { success = true, cartCount = totalQuantity, itemTotal, cartTotal, removed });
            }
            else
            {
                // ===== Session =====
                var cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>("Cart") ?? new List<CartItem>();
                var cartItem = cart.FirstOrDefault(item => item.ProductId == request.ProductId);

                if (cartItem != null)
                {
                    if (request.Quantity <= 0)
                    {
                        cart.Remove(cartItem);
                        removed = true;
                    }
                    else
                    {
                        cartItem.Quantity = request.Quantity;
                        itemTotal = cartItem.TotalPrice;
                    }
                    HttpContext.Session.SetObjectAsJson("Cart", cart);
                }

                var totalQuantity = cart.Sum(item => item.Quantity);
                var cartTotal = cart.Sum(item => item.TotalPrice);
                return Ok(new { success = true, cartCount = totalQuantity, itemTotal, cartTotal, removed });
            }
        }

        /// <summary>
        /// Xóa một sản phẩm khỏi giỏ hàng.
        /// </summary>
        [HttpDelete("remove/{productId}")]
        public async Task<IActionResult> RemoveItem(int productId)
        {
            var userId = GetUserId();

            if (userId != null)
            {
                var cartItem = await _context.CartItems
                    .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);
                if (cartItem != null)
                {
                    _context.CartItems.Remove(cartItem);
                    await _context.SaveChangesAsync();
                }

                var dbCart = await _context.CartItems.Where(c => c.UserId == userId).ToListAsync();
                var totalQuantity = dbCart.Sum(item => item.Quantity);
                var cartTotal = dbCart.Sum(item => item.TotalPrice);
                return Ok(new { success = true, cartCount = totalQuantity, cartTotal });
            }
            else
            {
                var cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>("Cart") ?? new List<CartItem>();
                var cartItem = cart.FirstOrDefault(item => item.ProductId == productId);
                if (cartItem != null)
                {
                    cart.Remove(cartItem);
                    HttpContext.Session.SetObjectAsJson("Cart", cart);
                }

                var totalQuantity = cart.Sum(item => item.Quantity);
                var cartTotal = cart.Sum(item => item.TotalPrice);
                return Ok(new { success = true, cartCount = totalQuantity, cartTotal });
            }
        }

        /// <summary>
        /// Xóa toàn bộ giỏ hàng.
        /// </summary>
        [HttpDelete("clear")]
        public async Task<IActionResult> ClearCart()
        {
            var userId = GetUserId();

            if (userId != null)
            {
                var items = await _context.CartItems.Where(c => c.UserId == userId).ToListAsync();
                _context.CartItems.RemoveRange(items);
                await _context.SaveChangesAsync();
            }

            HttpContext.Session.Remove("Cart");
            return Ok(new { success = true, cartCount = 0, cartTotal = 0 });
        }

        /// <summary>
        /// Áp dụng mã giảm giá và tính toán số tiền giảm.
        /// </summary>
        [HttpPost("apply-voucher")]
        public async Task<IActionResult> ApplyVoucher([FromBody] VoucherApplyRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Code))
            {
                return BadRequest(new { success = false, message = "Mã giảm giá không hợp lệ." });
            }

            var code = request.Code.Trim().ToUpper();
            var voucher = await _context.Vouchers.FirstOrDefaultAsync(v => v.Code == code && v.IsActive);

            if (voucher == null)
            {
                return NotFound(new { success = false, message = "Mã giảm giá không tồn tại hoặc đã bị vô hiệu hóa." });
            }

            if (voucher.ExpiryDate < DateTime.UtcNow)
            {
                return BadRequest(new { success = false, message = "Mã giảm giá đã hết hạn sử dụng." });
            }

            var cart = await GetCartAsync();
            var total = cart.Sum(item => item.TotalPrice);
            var discountAmount = (total * voucher.DiscountPercentage) / 100m;
            var newTotal = total - discountAmount;

            return Ok(new {
                success = true,
                message = $"Áp dụng mã giảm giá thành công! Giảm {voucher.DiscountPercentage}%.",
                code = voucher.Code,
                discountPercentage = voucher.DiscountPercentage,
                discountAmount = discountAmount,
                newTotal = newTotal
            });
        }
    }

    public class CartRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; } = 1;
    }

    public class VoucherApplyRequest
    {
        public string Code { get; set; } = string.Empty;
    }
}
