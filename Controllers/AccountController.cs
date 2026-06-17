using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using AspNetMvcApp.Models;
using AspNetMvcApp.Helpers;

namespace AspNetMvcApp.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly IWebHostEnvironment _webHostEnvironment;
    private readonly AppDbContext _context;

    public AccountController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager, IWebHostEnvironment webHostEnvironment, AppDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _webHostEnvironment = webHostEnvironment;
        _context = context;
    }

    /// <summary>
    /// Merge giỏ hàng từ Session (khách) vào Database (user đã đăng nhập)
    /// </summary>
    private async Task MergeSessionCartToDbAsync(string userId)
    {
        var sessionCart = HttpContext.Session.GetObjectFromJson<List<CartItem>>("Cart");
        if (sessionCart == null || !sessionCart.Any()) return;

        foreach (var sessionItem in sessionCart)
        {
            var dbItem = await _context.CartItems
                .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == sessionItem.ProductId);

            if (dbItem != null)
            {
                // Cộng dồn số lượng
                dbItem.Quantity += sessionItem.Quantity;
            }
            else
            {
                _context.CartItems.Add(new CartItem
                {
                    UserId = userId,
                    ProductId = sessionItem.ProductId,
                    ProductName = sessionItem.ProductName,
                    ImagePath = sessionItem.ImagePath,
                    Price = sessionItem.Price,
                    Quantity = sessionItem.Quantity
                });
            }
        }

        await _context.SaveChangesAsync();
        // Xóa session cart sau khi merge
        HttpContext.Session.Remove("Cart");
    }

    // GET: /Account/Login
    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null && await _userManager.IsInRoleAsync(user, "Admin"))
            {
                return RedirectToAction("Index", "ProductManagement", new { area = "Admin" });
            }
            return RedirectToAction("Index", "Products");
        }
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // POST: /Account/Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (ModelState.IsValid)
        {
            var result = await _signInManager.PasswordSignInAsync(
                model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                // Merge giỏ hàng Session vào DB cho user vừa đăng nhập
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user != null)
                {
                    await MergeSessionCartToDbAsync(user.Id);
                }

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                if (user != null && await _userManager.IsInRoleAsync(user, "Admin"))
                {
                    return RedirectToAction("Index", "ProductManagement", new { area = "Admin" });
                }

                return RedirectToAction("Index", "Products");
            }

            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không chính xác.");
        }

        return View(model);
    }

    // GET: /Account/Register
    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Products");
        }
        return View();
    }

    // POST: /Account/Register
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (ModelState.IsValid)
        {
            var user = new IdentityUser
            {
                UserName = model.Email,
                Email = model.Email
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                // Assign default "User" role
                await _userManager.AddToRoleAsync(user, "User");

                // Auto sign-in after registration
                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToAction("Index", "Products");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        return View(model);
    }

    // POST: /Account/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        // Xóa session cart khi đăng xuất (DB cart vẫn được giữ lại)
        HttpContext.Session.Remove("Cart");
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Products");
    }

    // GET: /Account/AccessDenied
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // GET: /Account/Profile
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        var orders = await _context.Orders
            .Where(o => o.UserId == user.Id)
            .Include(o => o.OrderDetails)
            .ThenInclude(od => od.Product)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();
        ViewBag.Orders = orders;

        return View(user);
    }

    // POST: /Account/Profile
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(IFormFile? avatarFile)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
        {
            return Challenge();
        }

        if (avatarFile != null && avatarFile.Length > 0)
        {
            var originalName = Path.GetFileName(avatarFile.FileName);
            var extension = Path.GetExtension(originalName);
            var uniqueName = "avatar_" + user.Id.Substring(0, 8) + "_" + Guid.NewGuid().ToString().Substring(0, 6) + extension;
            
            // Save to wwwroot/product/images/
            var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "product", "images");
            Directory.CreateDirectory(uploadsFolder);
            var filePath = Path.Combine(uploadsFolder, uniqueName);
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await avatarFile.CopyToAsync(fileStream);
            }

            // Remove existing AvatarPath claim if any
            var existingClaims = await _userManager.GetClaimsAsync(user);
            var avatarClaim = existingClaims.FirstOrDefault(c => c.Type == "AvatarPath");
            if (avatarClaim != null)
            {
                await _userManager.RemoveClaimAsync(user, avatarClaim);
                // Also try to delete old file
                var oldFilePath = Path.Combine(uploadsFolder, avatarClaim.Value);
                if (System.IO.File.Exists(oldFilePath))
                {
                    System.IO.File.Delete(oldFilePath);
                }
            }

            // Add new AvatarPath claim
            await _userManager.AddClaimAsync(user, new System.Security.Claims.Claim("AvatarPath", uniqueName));
            
            // Refresh sign in so that claims are updated in the cookie immediately!
            await _signInManager.RefreshSignInAsync(user);

            TempData["SuccessMessage"] = "Cập nhật ảnh đại diện thành công!";
        }
        else
        {
            TempData["ErrorMessage"] = "Vui lòng chọn một tệp ảnh.";
        }

        var orders = await _context.Orders
            .Where(o => o.UserId == user.Id)
            .Include(o => o.OrderDetails)
            .ThenInclude(od => od.Product)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();
        ViewBag.Orders = orders;

        return View(user);
    }

    // POST: /Account/ExternalLogin
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public IActionResult ExternalLogin(string provider, string? returnUrl = null)
    {
        var redirectUrl = Url.Action("ExternalLoginCallback", "Account", new { returnUrl });
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return Challenge(properties, provider);
    }

    // GET: /Account/ExternalLoginCallback
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? remoteError = null)
    {
        returnUrl = returnUrl ?? Url.Content("~/");
        if (remoteError != null)
        {
            ModelState.AddModelError(string.Empty, $"Lỗi từ dịch vụ ngoài: {remoteError}");
            return View("Login");
        }
        
        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info == null)
        {
            ModelState.AddModelError(string.Empty, "Không lấy được thông tin đăng nhập từ nhà cung cấp.");
            return View("Login");
        }

        var result = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);
        if (result.Succeeded)
        {
            return LocalRedirect(returnUrl);
        }

        // Tài khoản chưa liên kết hoặc chưa tồn tại
        var email = info.Principal.FindFirstValue(ClaimTypes.Email) 
                    ?? info.Principal.FindFirstValue("email"); // Fallback for Facebook
        
        if (email != null)
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
                var createResult = await _userManager.CreateAsync(user);
                if (createResult.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, "User");
                }
                else
                {
                    foreach (var error in createResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return View("Login");
                }
            }

            var addLoginResult = await _userManager.AddLoginAsync(user, info);
            if (addLoginResult.Succeeded)
            {
                await _signInManager.SignInAsync(user, isPersistent: false, info.LoginProvider);
                return LocalRedirect(returnUrl);
            }
        }

        ModelState.AddModelError(string.Empty, "Không thể đăng nhập bằng tài khoản này.");
        ViewData["ReturnUrl"] = returnUrl;
        return View("Login");
    }
}
