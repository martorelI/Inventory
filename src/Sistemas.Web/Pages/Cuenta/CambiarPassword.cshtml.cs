using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Sistemas.Web.Pages.Cuenta;

public class CambiarPasswordModel(UserManager<IdentityUser> usuarios, SignInManager<IdentityUser> signIn) : PageModel
{
    [BindProperty, Required(ErrorMessage = "Requerida"), DataType(DataType.Password)] public string Actual { get; set; } = "";
    [BindProperty, Required(ErrorMessage = "Requerida"), DataType(DataType.Password)] public string Nueva { get; set; } = "";
    [BindProperty, Compare(nameof(Nueva), ErrorMessage = "No coincide"), DataType(DataType.Password)] public string Confirmacion { get; set; } = "";

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var user = await usuarios.GetUserAsync(User);
        if (user is null) return Challenge();
        var r = await usuarios.ChangePasswordAsync(user, Actual, Nueva);
        if (!r.Succeeded)
        {
            foreach (var e in r.Errors) ModelState.AddModelError(string.Empty, Traducir(e));
            return Page();
        }
        await signIn.RefreshSignInAsync(user);
        TempData["Ok"] = "Contraseña actualizada.";
        return RedirectToPage("/Index");
    }

    internal static string Traducir(IdentityError e) => e.Code switch
    {
        "PasswordMismatch" => "La contraseña actual no es correcta.",
        "PasswordTooShort" => "La contraseña debe tener al menos 10 caracteres.",
        "PasswordRequiresDigit" => "La contraseña debe incluir al menos un número.",
        "PasswordRequiresLower" => "La contraseña debe incluir al menos una minúscula.",
        "PasswordRequiresUpper" => "La contraseña debe incluir al menos una mayúscula.",
        "DuplicateUserName" => "Ese nombre de usuario ya existe.",
        "InvalidUserName" => "El usuario solo puede tener letras, números y . _ - @",
        _ => e.Description,
    };
}
