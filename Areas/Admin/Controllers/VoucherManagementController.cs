using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AspNetMvcApp.Models;
using System.Threading.Tasks;
using System;

namespace AspNetMvcApp.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Employee")]
public class VoucherManagementController : Controller
{
    private readonly AppDbContext _context;

    public VoucherManagementController(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var vouchers = await _context.Vouchers.ToListAsync();
        return View(vouchers);
    }

    public IActionResult Create()
    {
        return View(new Voucher { ExpiryDate = DateTime.Today.AddMonths(1) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Voucher voucher)
    {
        if (ModelState.IsValid)
        {
            voucher.Code = voucher.Code.Trim().ToUpper();
            
            if (await _context.Vouchers.AnyAsync(v => v.Code == voucher.Code))
            {
                ModelState.AddModelError("Code", "Mã voucher này đã tồn tại.");
                return View(voucher);
            }

            _context.Add(voucher);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã thêm voucher mới thành công!";
            return RedirectToAction(nameof(Index));
        }
        return View(voucher);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var voucher = await _context.Vouchers.FindAsync(id);
        if (voucher == null)
        {
            return NotFound();
        }
        return View(voucher);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Voucher voucher)
    {
        if (id != voucher.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                voucher.Code = voucher.Code.Trim().ToUpper();
                
                if (await _context.Vouchers.AnyAsync(v => v.Code == voucher.Code && v.Id != id))
                {
                    ModelState.AddModelError("Code", "Mã voucher này đã tồn tại.");
                    return View(voucher);
                }

                _context.Update(voucher);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Cập nhật voucher thành công!";
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await VoucherExists(voucher.Id))
                {
                    return NotFound();
                }
                throw;
            }
            return RedirectToAction(nameof(Index));
        }
        return View(voucher);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var voucher = await _context.Vouchers.FirstOrDefaultAsync(v => v.Id == id);
        if (voucher == null)
        {
            return NotFound();
        }
        return View(voucher);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var voucher = await _context.Vouchers.FindAsync(id);
        if (voucher != null)
        {
            _context.Vouchers.Remove(voucher);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã xóa voucher thành công!";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> VoucherExists(int id)
    {
        return await _context.Vouchers.AnyAsync(e => e.Id == id);
    }
}
