using CampusIdentity.Data;
using CampusIdentity.Models;
using CampusIdentity.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusIdentity.Controllers;

[Authorize]
public class StudentsController(AppDbContext db, UserManager<ApplicationUser> users, IWebHostEnvironment environment, ILogger<StudentsController> logger) : Controller
{
    public async Task<IActionResult> Dashboard()
    {
        var user = await users.GetUserAsync(User);
        return user is null ? Challenge() : View(user);
    }

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        const int pageSize = 8;
        search = search?.Trim();
        var query = from user in db.Users
                    join link in db.UserRoles on user.Id equals link.UserId
                    join role in db.Roles on link.RoleId equals role.Id
                    where role.Name == "Student"
                    select user;
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.FirstName.Contains(search) || s.LastName.Contains(search) || s.Specialty.Contains(search));
        var total = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, pages);
        var students = await query.OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View(new StudentListViewModel { Students = students, Search = search, Page = page, PageSize = pageSize, TotalPages = pages, TotalCount = total });
    }

    [Authorize(Roles="Admin"), HttpGet]
    public IActionResult Create() => View("Edit", new StudentEditViewModel());

    [Authorize(Roles="Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StudentEditViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password)) ModelState.AddModelError(nameof(model.Password), "Құпиясөз міндетті.");
        if (model.Photo is not null && !ValidImage(model.Photo)) ModelState.AddModelError(nameof(model.Photo), "Тек 5 МБ дейінгі JPEG немесе PNG сурет жүктеңіз.");
        if (!ModelState.IsValid) return View("Edit", model);
        var user = new ApplicationUser { UserName = model.Email.Trim(), Email = model.Email.Trim(), FirstName = model.FirstName.Trim(), LastName = model.LastName.Trim(), Specialty = model.Specialty.Trim() };
        var created = await users.CreateAsync(user, model.Password!);
        if (!created.Succeeded) { AddErrors(created); return View("Edit", model); }
        var assigned = await users.AddToRoleAsync(user, "Student");
        if (!assigned.Succeeded) { await users.DeleteAsync(user); AddErrors(assigned); return View("Edit", model); }
        if (model.Photo is not null) { user.PhotoPath = await SaveImage(model.Photo); await users.UpdateAsync(user); }
        TempData["Notice"] = "Студент қосылды.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles="Admin"), HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var user = await FindStudent(id);
        return user is null ? NotFound() : View(new StudentEditViewModel { Id = user.Id, Email = user.Email ?? "", FirstName = user.FirstName, LastName = user.LastName, Specialty = user.Specialty, ExistingPhotoPath = user.PhotoPath });
    }

    [Authorize(Roles="Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(StudentEditViewModel model)
    {
        ModelState.Remove(nameof(model.Password));
        var user = model.Id is null ? null : await FindStudent(model.Id);
        if (user is null) return NotFound();
        if (model.Photo is not null && !ValidImage(model.Photo)) ModelState.AddModelError(nameof(model.Photo), "Тек 5 МБ дейінгі JPEG немесе PNG сурет жүктеңіз.");
        if (!ModelState.IsValid) { model.ExistingPhotoPath = user.PhotoPath; return View(model); }
        user.FirstName = model.FirstName.Trim(); user.LastName = model.LastName.Trim(); user.Specialty = model.Specialty.Trim();
        var update = await users.UpdateAsync(user);
        if (!update.Succeeded) { AddErrors(update); model.ExistingPhotoPath = user.PhotoPath; return View(model); }
        if (model.Photo is not null)
        {
            var old = user.PhotoPath;
            user.PhotoPath = await SaveImage(model.Photo);
            var photoUpdate = await users.UpdateAsync(user);
            if (!photoUpdate.Succeeded) { logger.LogError("Photo path update failed for student {StudentId}", user.Id); AddErrors(photoUpdate); return View(model); }
            DeleteImage(old);
        }
        TempData["Notice"] = "Профиль жаңартылды.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles="Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await FindStudent(id);
        if (user is null) return NotFound();
        var result = await users.DeleteAsync(user);
        if (result.Succeeded) { DeleteImage(user.PhotoPath); TempData["Notice"] = "Студент жойылды."; }
        else { logger.LogWarning("Student deletion failed for {StudentId}: {Errors}", id, string.Join(",", result.Errors.Select(e => e.Code))); TempData["Error"] = "Студентті жою мүмкін болмады."; }
        return RedirectToAction(nameof(Index));
    }

    private async Task<ApplicationUser?> FindStudent(string id)
    {
        var user = await users.FindByIdAsync(id);
        return user is not null && await users.IsInRoleAsync(user, "Student") ? user : null;
    }
    private void AddErrors(IdentityResult result) { foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description); }
    private static bool ValidImage(IFormFile file)
    {
        if (file.Length is <= 0 or > 5 * 1024 * 1024) return false;
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        using var stream = file.OpenReadStream();
        Span<byte> header = stackalloc byte[8];
        var read = stream.Read(header);
        return ext == ".jpg" && read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF
            || ext == ".jpeg" && read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF
            || ext == ".png" && read == 8 && header.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
    }
    private async Task<string> SaveImage(IFormFile file)
    {
        var folder = Path.Combine(environment.WebRootPath ?? "wwwroot", "uploads", "students");
        Directory.CreateDirectory(folder);
        var name = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        await using var target = System.IO.File.Create(Path.Combine(folder, name));
        await file.CopyToAsync(target);
        return $"/uploads/students/{name}";
    }
    private void DeleteImage(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        var root = Path.GetFullPath(Path.Combine(environment.WebRootPath ?? "wwwroot", "uploads", "students")) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(environment.WebRootPath ?? "wwwroot", path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
        if (full.StartsWith(root, StringComparison.Ordinal)) { try { System.IO.File.Delete(full); } catch (IOException ex) { logger.LogWarning(ex, "Unable to remove student photo"); } }
    }
}
