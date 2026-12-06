using CampusIdentity.Models;
using CampusIdentity.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CampusIdentity.Controllers;
public class AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, RoleManager<IdentityRole> roles) : Controller
{
    [AllowAnonymous, HttpGet] public IActionResult Register() => View();
    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        if (await users.FindByEmailAsync(model.Email) is not null) { ModelState.AddModelError(nameof(model.Email), "Бұл email тіркелген."); return View(model); }
        var user = new ApplicationUser { UserName = model.Email, Email = model.Email, FirstName = model.FirstName.Trim(), LastName = model.LastName.Trim() };
        var created = await users.CreateAsync(user, model.Password);
        if (!created.Succeeded) { foreach (var e in created.Errors) ModelState.AddModelError(string.Empty, e.Description); return View(model); }
        if (!await roles.RoleExistsAsync("Student"))
        {
            var role = await roles.CreateAsync(new IdentityRole("Student"));
            if (!role.Succeeded) { await users.DeleteAsync(user); foreach (var e in role.Errors) ModelState.AddModelError(string.Empty, e.Description); return View(model); }
        }
        var assigned = await users.AddToRoleAsync(user, "Student");
        if (!assigned.Succeeded) { await users.DeleteAsync(user); foreach (var e in assigned.Errors) ModelState.AddModelError(string.Empty, e.Description); return View(model); }
        await signIn.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Dashboard", "Students");
    }
    [AllowAnonymous, HttpGet] public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });
    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByEmailAsync(model.Email);
        if (user is null) { ModelState.AddModelError(string.Empty, "Email немесе құпиясөз қате."); return View(model); }
        var result = await signIn.PasswordSignInAsync(user.UserName!, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (!result.Succeeded) { ModelState.AddModelError(string.Empty, "Email немесе құпиясөз қате."); return View(model); }
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)) return LocalRedirect(model.ReturnUrl);
        return RedirectToAction("Dashboard", "Students");
    }
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return RedirectToAction("Index", "Home"); }
}
