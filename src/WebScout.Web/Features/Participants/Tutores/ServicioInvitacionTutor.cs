using System.Data;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebScout.Web.Features.Identity.Domain;
using WebScout.Web.Features.Identity.Services;
using WebScout.Web.Features.Participants.Domain;
using WebScout.Web.Infrastructure.Outbox.Services;
using WebScout.Web.Infrastructure.Persistence;
using WebScout.Web.Infrastructure.Tenancy;

namespace WebScout.Web.Features.Participants.Tutores;

public enum ResultadoActivacionTutor { Correcta, NoDisponible, ContrasenaNoValida }

public sealed class ServicioInvitacionTutor(WebScoutDbContext db, ITenantContext tenant, IUsuarioActual usuarioActual,
    IServicioAlcanceSeccion permisos, UserManager<UsuarioScout> cuentas, IServicioOutbox outbox,
    ProtectorAvisoActivacion protector, IConfiguration config, IHostEnvironment entorno)
{
    public async Task<IReadOnlyDictionary<int, DateTime>> InvitacionesPendientesAsync(Guid educando)
    {
        await ExigirGestionAsync();
        var org = tenant.CurrentTenantId;
        var filas = await db.TutelasInvitadas.AsNoTracking().Where(t => t.OrganizacionId == org && t.EducandoId == educando)
            .Join(db.InvitacionesTutor.AsNoTracking().Where(i => i.OrganizacionId == org && i.AceptadaUtc == null),
                t => t.InvitacionId, i => i.Id, (t, i) => new { t.PosicionContacto, i.CaducaUtc }).ToListAsync();
        return filas.GroupBy(f => f.PosicionContacto).ToDictionary(g => g.Key, g => g.Max(r => r.CaducaUtc));
    }

    public async Task InvitarAsync(Guid educando, int posicion, DatosInvitacionTutor datos, Uri origenNavegacion)
    {
        var actor = await ExigirGestionAsync();
        var org = tenant.CurrentTenantId;
        var correo = datos.Correo.Trim();
        var nombre = datos.Nombre.Trim();
        var telefono = string.IsNullOrWhiteSpace(datos.Telefono) ? null : datos.Telefono.Trim();
        if (nombre.Length is < 2 or > 150 || correo.Length > 254 || telefono?.Length > 40 ||
            !Enum.IsDefined(datos.Vinculo) || !MailAddress.TryCreate(correo, out var direccion) ||
            !string.Equals(correo, direccion.Address, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Indique el nombre y un correo válido para el tutor.");

        var origen = OrigenPermitido(origenNavegacion);
        var normalizado = cuentas.NormalizeEmail(correo)!;
        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var contacto = await db.ContactosTutorAsde.AsNoTracking().SingleOrDefaultAsync(c =>
                c.OrganizacionId == org && c.EducandoId == educando && c.Posicion == posicion);
            if (contacto == null || !await db.Educandos.AnyAsync(e => e.Id == educando && e.OrganizacionId == org && e.Activo))
                throw new KeyNotFoundException("El contacto o el educando no está disponible.");
            if (contacto.TutorVinculadoId.HasValue)
                throw new InvalidOperationException("El contacto ya tiene una cuenta vinculada.");
            if (await db.Users.AnyAsync(u => u.OrganizacionId == org && u.NormalizedEmail == normalizado))
                throw new InvalidOperationException("Ya existe una cuenta con este correo. Selecciónela en Vincular cuenta existente.");

            var ahora = DateTime.UtcNow;
            var existeOtraInvitacion = await db.TutelasInvitadas.AnyAsync(t => t.OrganizacionId == org &&
                t.EducandoId == educando && t.PosicionContacto == posicion && db.InvitacionesTutor.Any(i =>
                    i.Id == t.InvitacionId && i.AceptadaUtc == null && i.CaducaUtc > ahora && i.CorreoNormalizado != normalizado));
            if (existeOtraInvitacion)
                throw new InvalidOperationException("El contacto ya tiene una invitación vigente con otro correo.");

            var invitacion = await db.InvitacionesTutor.SingleOrDefaultAsync(i => i.OrganizacionId == org &&
                i.CorreoNormalizado == normalizado && i.AceptadaUtc == null);
            if (invitacion is not null && !string.Equals(invitacion.Nombre, nombre, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Este correo ya está asociado a una invitación para otro nombre. Revise la identidad del tutor.");

            var enviar = invitacion == null || invitacion.CaducaUtc <= ahora;
            string? codigo = null;
            if (enviar)
            {
                codigo = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
                if (invitacion == null)
                {
                    invitacion = new InvitacionTutor { OrganizacionId = org, Correo = correo,
                        CorreoNormalizado = normalizado, Nombre = nombre, Telefono = telefono, Huella = Huella(codigo) };
                    db.InvitacionesTutor.Add(invitacion);
                }
                else
                {
                    var anteriores = await db.TutelasInvitadas.Where(t => t.OrganizacionId == org &&
                        t.InvitacionId == invitacion.Id && t.EducandoId != educando).ToListAsync();
                    db.TutelasInvitadas.RemoveRange(anteriores);
                }
                invitacion.Huella = Huella(codigo);
                invitacion.CaducaUtc = ahora.AddDays(3);
                invitacion.Telefono = telefono;
            }
            var vigente = invitacion!;
            var tutela = await db.TutelasInvitadas.SingleOrDefaultAsync(t => t.OrganizacionId == org &&
                t.InvitacionId == vigente.Id && t.EducandoId == educando);
            if (tutela == null)
            {
                tutela = new TutelaInvitada { OrganizacionId = org, InvitacionId = vigente.Id, EducandoId = educando };
                db.TutelasInvitadas.Add(tutela);
            }
            else if (!enviar)
            {
                throw new InvalidOperationException("Este tutor ya tiene una invitación vigente para el educando.");
            }
            tutela.PosicionContacto = posicion;
            tutela.Vinculo = datos.Vinculo;
            tutela.AutorizaActividades = datos.AutorizaActividades;
            tutela.RecibeComunicaciones = datos.RecibeComunicaciones;

            if (codigo != null)
            {
                var enlace = new Uri(origen, "/activar-tutor#" + codigo).AbsoluteUri;
                var texto = "Secretaría te invita a activar tu cuenta familiar en WebScout. El enlace caduca en tres días.\n" + enlace;
                var html = "<p>Secretaría te invita a activar tu cuenta familiar en WebScout. El enlace caduca en tres días.</p>" +
                    $"<p><a href=\"{WebUtility.HtmlEncode(enlace)}\">Activar cuenta familiar</a></p>";
                await outbox.EncolarMensajeAsync(org, ProtectorAvisoActivacion.TipoEvento, correo, nombre,
                    "Activa tu cuenta familiar en WebScout", protector.Proteger(html), protector.Proteger(texto),
                    claveDeduplicacion: $"activar-tutor-{vigente.Huella}", guardarInmediatamente: false);
            }

            db.AgregarEventoCenso(org, actor, educando, nameof(Educando), "InvitacionTutorCreada");
            await db.SaveChangesAsync();
            await transaccion.CommitAsync();
        }
        catch (Exception ex) when (Conflicto(ex))
        {
            db.ChangeTracker.Clear();
            throw new InvalidOperationException("La invitación cambió en otra sesión. Vuelva a abrir la ficha.", ex);
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<ResultadoActivacionTutor> ActivarAsync(string codigo, string contrasena)
    {
        var org = tenant.CurrentTenantId;
        if (org == Guid.Empty || codigo.Length != 43 || codigo.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_'))
            return ResultadoActivacionTutor.NoDisponible;
        if (contrasena.Length is < 12 or > 128 || string.IsNullOrWhiteSpace(contrasena))
            return ResultadoActivacionTutor.ContrasenaNoValida;

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var huella = Huella(codigo);
            var invitacion = await db.InvitacionesTutor.SingleOrDefaultAsync(i => i.OrganizacionId == org && i.Huella == huella);
            var ahora = DateTime.UtcNow;
            if (invitacion == null || invitacion.AceptadaUtc.HasValue || invitacion.CaducaUtc <= ahora ||
                await db.Users.AnyAsync(u => u.OrganizacionId == org && u.NormalizedEmail == invitacion.CorreoNormalizado))
                return ResultadoActivacionTutor.NoDisponible;

            var vinculables = await db.TutelasInvitadas.Where(t => t.OrganizacionId == org && t.InvitacionId == invitacion.Id)
                .Join(db.ContactosTutorAsde.Where(c => c.OrganizacionId == org && c.TutorVinculadoId == null),
                    t => new { t.EducandoId, Posicion = t.PosicionContacto }, c => new { c.EducandoId, c.Posicion },
                    (t, c) => new { Tutela = t, Contacto = c })
                .Join(db.Educandos.Where(e => e.OrganizacionId == org && e.Activo),
                    tc => tc.Tutela.EducandoId, e => e.Id, (tc, e) => new { tc.Tutela, tc.Contacto, Educando = e })
                .ToListAsync();
            if (vinculables.Count == 0) return ResultadoActivacionTutor.NoDisponible;

            var usuario = new UsuarioScout
            {
                Id = Guid.NewGuid(), OrganizacionId = org, NombreCompleto = invitacion.Nombre,
                Email = invitacion.Correo, EmailConfirmed = true, PhoneNumber = invitacion.Telefono,
                UserName = Guid.NewGuid().ToString("N")
            };
            var resultado = await cuentas.CreateAsync(usuario, contrasena);
            if (!resultado.Succeeded)
            {
                db.ChangeTracker.Clear();
                return resultado.Errors.Any(e => e.Code.StartsWith("Password", StringComparison.Ordinal))
                    ? ResultadoActivacionTutor.ContrasenaNoValida : ResultadoActivacionTutor.NoDisponible;
            }
            var rol = await cuentas.AddToRoleAsync(usuario, RolesScout.Familia);
            if (!rol.Succeeded)
                throw new InvalidOperationException("No se pudo activar el rol de Familia.");

            foreach (var item in vinculables)
            {
                db.TutelasEducandos.Add(new TutelaEducando
                {
                    OrganizacionId = org, EducandoId = item.Educando.Id, TutorId = usuario.Id,
                    Vinculo = item.Tutela.Vinculo, AccesoPortal = true, AutorizaActividades = item.Tutela.AutorizaActividades,
                    RecibeComunicaciones = item.Tutela.RecibeComunicaciones
                });
                item.Contacto.TutorVinculadoId = usuario.Id;
                item.Educando.TutorLegalId ??= usuario.Id;
                item.Educando.FechaActualizacionUtc = ahora;
                db.AgregarEventoCenso(org, usuario.Id, item.Educando.Id, nameof(Educando), "InvitacionTutorAceptada");
            }

            invitacion.AceptadaUtc = ahora;
            invitacion.TutorId = usuario.Id;
            await db.SaveChangesAsync();
            await transaccion.CommitAsync();
            return ResultadoActivacionTutor.Correcta;
        }
        catch (Exception ex) when (Conflicto(ex))
        {
            db.ChangeTracker.Clear();
            return ResultadoActivacionTutor.NoDisponible;
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task<Guid> ExigirGestionAsync()
    {
        var actor = await usuarioActual.ObtenerIdAsync();
        var alcance = await permisos.ObtenerAlcanceAsync();
        if (actor is not Guid id || tenant.CurrentTenantId == Guid.Empty || !alcance.GestionaCensoAdministrativo ||
            !await db.Users.AnyAsync(u => u.OrganizacionId == tenant.CurrentTenantId && u.Id == id && u.Activo))
            throw new KeyNotFoundException("La invitación no está disponible para esta cuenta.");
        return id;
    }

    private Uri OrigenPermitido(Uri origen)
    {
        var dominio = config["Tenancy:BaseDomain"] ?? ExtractorSlugTenant.DominioBasePorDefecto;
        var hostEsperado = $"{tenant.TenantSlug}.{dominio}";
        if (origen.IsAbsoluteUri && origen.Scheme == Uri.UriSchemeHttps &&
            string.Equals(origen.Host, hostEsperado, StringComparison.OrdinalIgnoreCase))
            return new UriBuilder(Uri.UriSchemeHttps, hostEsperado).Uri;
        var hostLocal = $"{tenant.TenantSlug}.localhost";
        if (entorno.IsDevelopment() && origen.IsAbsoluteUri && origen.Scheme is "https" or "http" &&
            string.Equals(origen.Host, hostLocal, StringComparison.OrdinalIgnoreCase))
            return new UriBuilder(origen.Scheme, hostLocal, origen.Port).Uri;
        throw new InvalidOperationException("Abra Secretaría desde el dominio del grupo para invitar tutores.");
    }

    private static string Huella(string codigo) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(codigo)));

    private static bool Conflicto(Exception ex) => ex is DbUpdateConcurrencyException ||
        (ex is DbUpdateException ? ex.InnerException : ex) is PostgresException
        { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected };
}
