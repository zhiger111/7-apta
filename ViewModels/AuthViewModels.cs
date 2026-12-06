using System.ComponentModel.DataAnnotations;
using CampusIdentity.Models;

namespace CampusIdentity.ViewModels;
public class RegisterViewModel
{
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = "";
    [Required, StringLength(60, MinimumLength=2)] public string FirstName { get; set; } = "";
    [Required, StringLength(60, MinimumLength=2)] public string LastName { get; set; } = "";
    [Required, DataType(DataType.Password), MinLength(8)] public string Password { get; set; } = "";
    [Required, DataType(DataType.Password), Compare(nameof(Password))] public string ConfirmPassword { get; set; } = "";
}
public class LoginViewModel
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class StudentEditViewModel
{
    public string? Id { get; set; }
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = "";
    [Required, StringLength(60, MinimumLength=2)] public string FirstName { get; set; } = "";
    [Required, StringLength(60, MinimumLength=2)] public string LastName { get; set; } = "";
    [StringLength(100)] public string Specialty { get; set; } = "";
    [DataType(DataType.Password), MinLength(8)] public string? Password { get; set; }
    public IFormFile? Photo { get; set; }
    public string? ExistingPhotoPath { get; set; }
}

public class StudentListViewModel
{
    public IReadOnlyList<ApplicationUser> Students { get; init; } = Array.Empty<ApplicationUser>();
    public string? Search { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages { get; init; }
    public int TotalCount { get; init; }
}
