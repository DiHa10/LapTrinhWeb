using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using AspNetMvcApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AspNetMvcApp.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Employee")]
public class DashboardController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public DashboardController(AppDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.TotalProducts = await _context.Products.CountAsync();
        ViewBag.TotalCategories = await _context.Categories.CountAsync();
        ViewBag.TotalUsers = _userManager.Users.Count();
        ViewBag.InStockProducts = await _context.Products.CountAsync(p => p.StockStatus == "InStock");
        ViewBag.LowStockProducts = await _context.Products.CountAsync(p => p.StockStatus == "LowStock");
        ViewBag.OutOfStockProducts = await _context.Products.CountAsync(p => p.StockStatus == "OutOfStock");
        ViewBag.FeaturedProducts = await _context.Products.CountAsync(p => p.IsFeatured);

        // Sales report calculations
        var completedOrders = await _context.Orders
            .Where(o => o.Status == "Completed" || o.Status == "Shipped")
            .ToListAsync();

        ViewBag.TotalSalesAmount = completedOrders.Sum(o => o.TotalAmount);
        ViewBag.TotalOrdersCount = completedOrders.Count;

        // Group by Date for the last 7 days
        var last7Days = Enumerable.Range(0, 7)
            .Select(i => DateTime.Today.AddDays(-i))
            .Reverse()
            .ToList();

        var dailySalesLabels = last7Days.Select(d => d.ToString("dd/MM")).ToList();
        var dailySalesData = last7Days.Select(d => 
            completedOrders.Where(o => o.OrderDate.Date == d.Date).Sum(o => o.TotalAmount)
        ).ToList();

        ViewBag.DailySalesLabels = dailySalesLabels;
        ViewBag.DailySalesData = dailySalesData;

        // Group by Month for the last 6 months
        var last6Months = Enumerable.Range(0, 6)
            .Select(i => DateTime.Today.AddMonths(-i))
            .Reverse()
            .ToList();

        var monthlySalesLabels = last6Months.Select(m => m.ToString("MM/yyyy")).ToList();
        var monthlySalesData = last6Months.Select(m => 
            completedOrders.Where(o => o.OrderDate.Month == m.Month && o.OrderDate.Year == m.Year).Sum(o => o.TotalAmount)
        ).ToList();

        ViewBag.MonthlySalesLabels = monthlySalesLabels;
        ViewBag.MonthlySalesData = monthlySalesData;

        return View();
    }
}
