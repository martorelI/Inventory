using Sistemas.Core.Services;

namespace Sistemas.Web.Infraestructura;

public class UsuarioActualWeb(IHttpContextAccessor http) : IUsuarioActual
{
    public string Nombre => http.HttpContext?.User.Identity?.Name ?? "sistema";
}
