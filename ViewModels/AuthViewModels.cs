using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace FarmSpect.ViewModels;

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; } = true;
    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(20), Phone]
    [Display(Name = "Mobile number")]
    public string MobileNumber { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Region { get; set; } = "CAR";

    [Required, StringLength(100)]
    public string City { get; set; } = "La Trinidad";

    [Required]
    public string Role { get; set; } = "Producer"; // Producer or Buyer

    [Required, DataType(DataType.Password), MinLength(6)]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Display(Name = "Valid ID (JPG, PNG, or PDF)")]
    public IFormFile? ValidIdFile { get; set; }
}