using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Sistemas.Web.Pages.Cuenta;

[AllowAnonymous]
public class LoginModel(SignInManager<IdentityUser> signIn) : PageModel
{
    [BindProperty, Required(ErrorMessage = "Escribe tu usuario")] public string Usuario { get; set; } = "";
    [BindProperty, Required(ErrorMessage = "Escribe tu contraseña"), DataType(DataType.Password)] public string Password { get; set; } = "";
    [BindProperty] public bool Recordarme { get; set; }
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var r = await signIn.PasswordSignInAsync(Usuario.Trim(), Password, Recordarme, lockoutOnFailure: true);
        if (r.Succeeded) return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/");
        ModelState.AddModelError(string.Empty, r.IsLockedOut
            ? "Cuenta bloqueada por demasiados intentos. Espera unos minutos o pide a un administrador que la desbloquee."
            : "Usuario o contraseña incorrectos.");
        return Page();
    }
}
