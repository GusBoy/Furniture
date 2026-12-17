using System.ComponentModel.DataAnnotations;

namespace Admin.Hosting.Account;

/// <summary>The sign-in form; the field names are those of the old LoginViewModel (Login, Pwd).</summary>
public sealed class LoginInput
{
    [Display(Name = "Login")]
    public string? Login { get; set; }

    [Display(Name = "Pwd")]
    [DataType(DataType.Password)]
    public string? Pwd { get; set; }
}
