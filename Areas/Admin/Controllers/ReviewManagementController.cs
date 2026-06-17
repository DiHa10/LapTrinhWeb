using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AspNetMvcApp.Models;
using System.Threading.Tasks;
using System.Linq;

namespace AspNetMvcApp.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Employee")]
public class ReviewManagementController : Controller
{
    private readonly AppDbContext _context;

    public ReviewManagementController(AppDbContext context)
    {
        _context = context;
    }

    // GET: Admin/ReviewManagement
    public async Task<IActionResult> Index(string? searchTerm, int? filterRating)
    {
        var query = _context.ProductReviews
            .Include(r => r.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(r =>
                r.Comment.ToLower().Contains(term) ||
                r.UserEmail.ToLower().Contains(term) ||
                (r.Product != null && r.Product.Name.ToLower().Contains(term)));
        }

        if (filterRating.HasValue && filterRating.Value >= 1 && filterRating.Value <= 5)
        {
            query = query.Where(r => r.Rating == filterRating.Value);
        }

        var reviews = await query
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        ViewBag.SearchTerm = searchTerm;
        ViewBag.FilterRating = filterRating;
        ViewBag.TotalReviews = reviews.Count;
        ViewBag.AverageRating = reviews.Any() ? reviews.Average(r => r.Rating) : 0;

        return View(reviews);
    }

    // GET: Admin/ReviewManagement/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var review = await _context.ProductReviews
            .Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (review == null)
        {
            return NotFound();
        }

        return View(review);
    }

    // GET: Admin/ReviewManagement/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var review = await _context.ProductReviews
            .Include(r => r.Product)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (review == null)
        {
            return NotFound();
        }

        return View(review);
    }

    // POST: Admin/ReviewManagement/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var review = await _context.ProductReviews.FindAsync(id);
        if (review != null)
        {
            _context.ProductReviews.Remove(review);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã xóa đánh giá thành công!";
        }
        return RedirectToAction(nameof(Index));
    }
}
