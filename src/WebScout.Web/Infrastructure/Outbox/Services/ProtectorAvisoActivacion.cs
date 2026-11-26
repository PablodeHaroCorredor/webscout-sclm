using Microsoft.AspNetCore.DataProtection;

namespace WebScout.Web.Infrastructure.Outbox.Services;

public sealed class ProtectorAvisoActivacion(IDataProtectionProvider proveedor)
{
    public const string TipoEvento = "ActivacionCuentaTutor";
    private readonly IDataProtector _protector = proveedor.CreateProtector("WebScout.Outbox.ActivacionTutor.v1");

    public string Proteger(string contenido) => _protector.Protect(contenido);
    public string Leer(string contenido) => _protector.Unprotect(contenido);
}
