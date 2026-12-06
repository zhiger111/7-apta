using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace CampusIdentity.Models;

public class ApplicationUser : IdentityUser
{
    [Required, StringLength(60)] public string FirstName { get; set; } = string.Empty;
    [Required, StringLength(60)] public string LastName { get; set; } = string.Empty;
    [StringLength(100)] public string Specialty { get; set; } = string.Empty;
    [StringLength(260)] public string? PhotoPath { get; set; }
}
