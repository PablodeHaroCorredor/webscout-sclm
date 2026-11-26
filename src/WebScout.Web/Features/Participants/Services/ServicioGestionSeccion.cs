using Microsoft.EntityFrameworkCore;
using WebScout.Web.Features.Identity.Services;
using WebScout.Web.Features.Participants.Domain;
using WebScout.Web.Infrastructure.Persistence;

namespace WebScout.Web.Features.Participants.Services;

/// <summary>Datos del educando que puede corregir quien gestiona su sección. La rama y la ficha médica quedan fuera.</summary>
public sealed record DatosEducandoEditables(
    string Nombre,
    string Apellidos,
    DateOnly FechaNacimiento,
    string? Dni,
    string? Sexo);

/// <summary>
/// Gestión de los educandos de una sección: corregir datos, dar de baja y reactivar.
/// Reservada al Coordinador de esa sección y a quien tiene alcance global (Coordinación, Administración).
/// </summary>
public interface IServicioGestionSeccion
{
    /// <summary>Educandos dados de baja visibles para el usuario actual (su sección o todas con alcance global).</summary>
    Task<IReadOnlyList<Educando>> ObtenerBajasAsync();

    Task ActualizarDatosAsync(Guid educandoId, DatosEducandoEditables datos);

    Task DarDeBajaAsync(Guid educandoId, string motivo, DateOnly? fechaEfectiva = null);

    Task ReactivarAsync(Guid educandoId, DateOnly? fechaEfectiva = null);
}

public sealed class ServicioGestionSeccion(
    WebScoutDbContext db,
    IServicioAlcanceSeccion servicioAlcance,
    IUsuarioActual usuarioActual) : IServicioGestionSeccion
{
    // Misma respuesta para «no existe» y «no es de su sección»: no se confirma la existencia de educandos ajenos
    private const string NoDisponible = "El educando no existe o no pertenece a su sección.";

    public async Task<IReadOnlyList<Educando>> ObtenerBajasAsync()
    {
        var alcance = await servicioAlcance.ObtenerAlcanceAsync();
        if (!alcance.TieneAccesoKraal)
        {
            return [];
        }

        var consulta = db.Educandos.AsNoTracking()
            .Include(e => e.TutorLegal)
            .Where(e => !e.Activo);

        if (!alcance.EsGlobal)
        {
            consulta = consulta.Where(e => e.RamaActual == alcance.Rama);
        }

        return await consulta
            .OrderBy(e => e.RamaActual)
            .ThenBy(e => e.Apellidos)
            .ThenBy(e => e.Nombre)
            .ToListAsync();
    }

    public async Task ActualizarDatosAsync(Guid educandoId, DatosEducandoEditables datos)
    {
        Validar(datos);
        var educando = await CargarGestionableAsync(educandoId);

        educando.Nombre = datos.Nombre.Trim();
        educando.Apellidos = datos.Apellidos.Trim();
        educando.FechaNacimiento = datos.FechaNacimiento;
        educando.Dni = string.IsNullOrWhiteSpace(datos.Dni) ? null : datos.Dni.Trim().ToUpperInvariant();
        educando.Sexo = string.IsNullOrWhiteSpace(datos.Sexo) ? null : datos.Sexo.Trim();
        var modificados = db.Entry(educando).Properties.Where(p => p.IsModified).Select(p => p.Metadata.Name).ToArray();
        if (modificados.Length == 0) return;
        await GuardarEventoAsync(educando, "EducandoDatosActualizados", detalles: string.Join(", ", modificados));
    }

    public async Task DarDeBajaAsync(Guid educandoId, string motivo, DateOnly? fechaEfectiva = null)
    {
        if (string.IsNullOrWhiteSpace(motivo))
        {
            throw new ArgumentException("Indique el motivo de la baja.", nameof(motivo));
        }

        var educando = await CargarGestionableAsync(educandoId);
        if (!educando.Activo)
        {
            return;
        }

        var fecha = fechaEfectiva ?? PertenenciaDelCenso.HoyEnEspana();
        await db.CerrarPeriodoAsync(educando.OrganizacionId, educando.Id, false, fecha, motivo, educando.FechaNacimiento);
        educando.Activo = false;
        educando.FechaBaja = fecha;
        educando.MotivoBaja = motivo.Trim();

        await GuardarEventoAsync(educando, "EducandoBaja", fecha);
    }

    public async Task ReactivarAsync(Guid educandoId, DateOnly? fechaEfectiva = null)
    {
        var educando = await CargarGestionableAsync(educandoId);
        if (educando.Activo)
        {
            return;
        }

        var fecha = fechaEfectiva ?? PertenenciaDelCenso.HoyEnEspana();
        await db.AbrirPeriodoAsync(educando.OrganizacionId, educando.Id, false, fecha, educando.FechaNacimiento);
        educando.Activo = true;
        educando.FechaBaja = null;
        educando.MotivoBaja = null;
        await GuardarEventoAsync(educando, "EducandoReactivado", fecha);
    }

    private async Task GuardarEventoAsync(Educando educando, string accion, DateOnly? efectiva = null, string? detalles = null)
    {
        educando.FechaActualizacionUtc = DateTime.UtcNow;
        db.AgregarEventoCenso(educando.OrganizacionId, await usuarioActual.ObtenerIdAsync(), educando.Id,
            nameof(Educando), accion, efectiva, detalles: detalles);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex)
        {
            db.ChangeTracker.Clear();
            throw new InvalidOperationException("El censo cambió durante la operación. Vuelva a abrir la ficha.", ex);
        }
    }

    /// <summary>Carga el educando solo si el usuario actual puede gestionar su sección.</summary>
    private async Task<Educando> CargarGestionableAsync(Guid educandoId)
    {
        var educando = await db.Educandos.FirstOrDefaultAsync(e => e.Id == educandoId);
        var alcance = await servicioAlcance.ObtenerAlcanceAsync();

        if (educando == null || (!alcance.GestionaCensoAdministrativo && !alcance.PuedeGestionar(educando.RamaActual)))
        {
            throw new InvalidOperationException(NoDisponible);
        }

        return educando;
    }

    internal static void Validar(DatosEducandoEditables datos)
    {
        if (string.IsNullOrWhiteSpace(datos.Nombre) || datos.Nombre.Trim().Length > 100)
        {
            throw new ArgumentException("El nombre es obligatorio (máximo 100 caracteres).");
        }

        if (string.IsNullOrWhiteSpace(datos.Apellidos) || datos.Apellidos.Trim().Length > 150)
        {
            throw new ArgumentException("Los apellidos son obligatorios (máximo 150 caracteres).");
        }

        if (datos.FechaNacimiento >= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentException("La fecha de nacimiento debe ser anterior a hoy.");
        }

        if (datos.Dni?.Trim().Length > 20 || datos.Sexo?.Trim().Length > 20)
        {
            throw new ArgumentException("El DNI y el sexo admiten como máximo 20 caracteres.");
        }
    }

}
