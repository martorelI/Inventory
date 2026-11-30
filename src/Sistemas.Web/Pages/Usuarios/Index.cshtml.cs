using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistemas.Web.Infraestructura;
using Sistemas.Web.Pages.Cuenta;

namespace Sistemas.Web.Pages.Usuarios;

public class IndexModel(UserManager<IdentityUser> usuarios) : PageModel
{
    public record Fila(string Id, string Usuario, bool EsAdmin, bool Bloqueado);
    public List<Fila> Filas { get; private set; } = [];

    [BindProperty] public string NuevoUsuario { get; set; } = "";
    [BindProperty] public string NuevoPassword { get; set; } = "";
    [BindProperty] public bool NuevoEsAdmin { get; set; }

    public async Task OnGetAsync()
    {
        var admins = (await usuarios.GetUsersInRoleAsync(Inicializacion.RolAdmin)).Select(u => u.Id).ToHashSet();
        Filas = (await usuarios.Users.OrderBy(u => u.UserName).ToListAsync())
            .Select(u => new Fila(u.Id, u.UserName!, admins.Contains(u.Id), u.LockoutEnd > DateTimeOffset.UtcNow))
            .ToList();
    }

    public async Task<IActionResult> OnPostCrearAsync()
    {
        var user = new IdentityUser(NuevoUsuario.Trim());
        var r = await usuarios.CreateAsync(user, NuevoPassword);
        if (r.Succeeded && NuevoEsAdmin) r = await usuarios.AddToRoleAsync(user, Inicializacion.RolAdmin);
        return Resultado(r, $"Usuario {user.UserName} creado.");
    }

    public async Task<IActionResult> OnPostPasswordAsync(string id, string password)
    {
        var user = await usuarios.FindByIdAsync(id);
        if (user is null) return NotFound();
        var token = await usuarios.GeneratePasswordResetTokenAsync(user);
        var r = await usuarios.ResetPasswordAsync(user, token, password);
        if (r.Succeeded) await usuarios.SetLockoutEndDateAsync(user, null);
        return Resultado(r, $"Contraseña de {user.UserName} restablecida.");
    }

    public async Task<IActionResult> OnPostAdminAsync(string id)
    {
        var user = await usuarios.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (user.UserName == User.Identity?.Name)
            return Error("No puedes quitarte el rol de administrador a ti mismo.");
        var r = await usuarios.IsInRoleAsync(user, Inicializacion.RolAdmin)
            ? await usuarios.RemoveFromRoleAsync(user, Inicializacion.RolAdmin)
            : await usuarios.AddToRoleAsync(user, Inicializacion.RolAdmin);
        return Resultado(r, $"Permisos de {user.UserName} actualizados.");
    }

    public async Task<IActionResult> OnPostBloquearAsync(string id)
    {
        var user = await usuarios.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (user.UserName == User.Identity?.Name) return Error("No puedes bloquear tu propia cuenta.");
        var bloqueado = user.LockoutEnd > DateTimeOffset.UtcNow;
        await usuarios.SetLockoutEnabledAsync(user, true);
        var r = await usuarios.SetLockoutEndDateAsync(user, bloqueado ? null : DateTimeOffset.MaxValue);
        return Resultado(r, bloqueado ? $"{user.UserName} desbloqueado." : $"{user.UserName} bloqueado.");
    }

    private IActionResult Resultado(IdentityResult r, string ok)
    {
        if (r.Succeeded) TempData["Ok"] = ok;
        else TempData["Error"] = string.Join(" ", r.Errors.Select(CambiarPasswordModel.Traducir));
        return RedirectToPage();
    }

    private IActionResult Error(string mensaje)
    {
        TempData["Error"] = mensaje;
        return RedirectToPage();
    }
}
