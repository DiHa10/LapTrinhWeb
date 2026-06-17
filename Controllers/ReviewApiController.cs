using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AspNetMvcApp.Models;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace AspNetMvcApp.Controllers
{
    [ApiController]
    [Route("api/reviews")]
    public class ReviewApiController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReviewApiController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddReview([FromBody] ReviewRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Comment) || request.Rating < 1 || request.Rating > 5)
            {
                return BadRequest(new { success = false, message = "Dữ liệu đánh giá không hợp lệ." });
            }

            if (User.Identity?.IsAuthenticated != true)
            {
                return Unauthorized(new { success = false, message = "Bạn cần đăng nhập để gửi đánh giá." });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userEmail = User.Identity.Name ?? "User";

            // Check if product exists
            var product = await _context.Products.Include(p => p.ProductReviews).FirstOrDefaultAsync(p => p.Id == request.ProductId);
            if (product == null)
            {
                return NotFound(new { success = false, message = "Không tìm thấy sản phẩm." });
            }

            // Check if user has purchased the product
            var hasPurchased = await _context.Orders
                .Where(o => o.UserId == userId)
                .AnyAsync(o => o.OrderDetails.Any(od => od.ProductId == request.ProductId));

            if (!hasPurchased)
            {
                return BadRequest(new { success = false, message = "Bạn chỉ có thể đánh giá những sản phẩm mà bạn đã đặt mua." });
            }

            // Check if user already reviewed this product
            var existingReview = await _context.ProductReviews
                .FirstOrDefaultAsync(r => r.ProductId == request.ProductId && r.UserId == userId);
            if (existingReview != null)
            {
                return BadRequest(new { success = false, message = "Bạn đã đánh giá sản phẩm này rồi." });
            }

            // Add new review
            var review = new ProductReview
            {
                ProductId = request.ProductId,
                UserId = userId ?? string.Empty,
                UserEmail = userEmail,
                Rating = request.Rating,
                Comment = request.Comment,
                CreatedAt = DateTime.UtcNow
            };

            _context.ProductReviews.Add(review);
            await _context.SaveChangesAsync();

            // Recalculate average rating of the product
            var allReviews = await _context.ProductReviews.Where(r => r.ProductId == request.ProductId).ToListAsync();
            double avgRating = allReviews.Any() ? allReviews.Average(r => r.Rating) : 0;
            
            // Round to 1 decimal place
            product.Rating = Math.Round(avgRating, 1);
            await _context.SaveChangesAsync();

            return Ok(new { 
                success = true, 
                message = "Cảm ơn bạn đã đánh giá sản phẩm!", 
                newRating = product.Rating,
                review = new {
                    userEmail = review.UserEmail,
                    rating = review.Rating,
                    comment = review.Comment,
                    createdAt = review.CreatedAt.ToString("dd/MM/yyyy HH:mm")
                }
            });
        }
    }

    public class ReviewRequest
    {
        public int ProductId { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; } = string.Empty;
    }
}
