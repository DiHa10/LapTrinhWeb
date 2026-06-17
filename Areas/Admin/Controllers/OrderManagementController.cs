using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AspNetMvcApp.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace AspNetMvcApp.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Employee")]
public class OrderManagementController : Controller
{
    private readonly AppDbContext _context;

    public OrderManagementController(AppDbContext context)
    {
        _context = context;
    }

    // GET: Admin/OrderManagement
    public async Task<IActionResult> Index(string? statusFilter)
    {
        var query = _context.Orders.AsQueryable();

        if (!string.IsNullOrWhiteSpace(statusFilter) && statusFilter != "All")
        {
            query = query.Where(o => o.Status == statusFilter);
        }

        var orders = await query
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        ViewBag.SelectedStatus = statusFilter ?? "All";
        return View(orders);
    }

    // GET: Admin/OrderManagement/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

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

    // POST: Admin/OrderManagement/UpdateStatus
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        var order = await _context.Orders.FindAsync(id);
        if (order == null)
        {
            return NotFound();
        }

        string[] validStatuses = { "Pending", "Processing", "Shipped", "Cancelled" };
        if (validStatuses.Contains(status))
        {
            order.Status = status;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Cập nhật trạng thái đơn hàng thành công!";
        }
        else
        {
            TempData["ErrorMessage"] = "Trạng thái đơn hàng không hợp lệ.";
        }

        return RedirectToAction(nameof(Details), new { id = order.Id });
    }

    // POST: Admin/OrderManagement/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await _context.Orders.FindAsync(id);
        if (order != null)
        {
            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Xóa đơn hàng thành công!";
        }
        return RedirectToAction(nameof(Index));
    }
}
