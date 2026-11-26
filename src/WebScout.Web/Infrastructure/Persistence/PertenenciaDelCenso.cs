using Microsoft.EntityFrameworkCore;
using WebScout.Web.Common.Domain;
using WebScout.Web.Features.Audit.Domain;
using WebScout.Web.Features.Participants.Domain;

namespace WebScout.Web.Infrastructure.Persistence;

internal static class PertenenciaDelCenso
{
    public static DateOnly HoyEnEspana() => DateOnly.FromDateTime(DateTime.UtcNow.AHoraEspana());

    public static IQueryable<PeriodoPertenencia> PeriodosDe(this WebScoutDbContext db, Guid org, Guid titular, bool adulto) =>
        db.PeriodosPertenencia.Where(p => p.OrganizacionId == org &&
            (adulto ? p.AdultoId == titular : p.EducandoId == titular));

    public static PeriodoPertenencia NuevoPeriodo(this WebScoutDbContext db, Guid org, Guid titular, bool adulto,
        DateOnly? alta, string origen)
    {
        var periodo = new PeriodoPertenencia
        {
            OrganizacionId = org, AdultoId = adulto ? titular : null, EducandoId = adulto ? null : titular,
            FechaAlta = alta, OrigenAlta = origen
        };
        db.PeriodosPertenencia.Add(periodo);
        return periodo;
    }

    public static void ValidarFecha(DateOnly fecha, DateOnly? nacimiento = null)
    {
        if (fecha > HoyEnEspana() || fecha == DateOnly.MinValue || fecha < nacimiento)
            throw new ArgumentException("La fecha efectiva debe estar entre el nacimiento y hoy.");
    }

    public static async Task<PeriodoPertenencia> AbrirPeriodoAsync(this WebScoutDbContext db, Guid org, Guid titular,
        bool adulto, DateOnly fecha, DateOnly? nacimiento = null)
    {
        ValidarFecha(fecha, nacimiento);
        var periodos = db.PeriodosDe(org, titular, adulto);
        if (await periodos.AnyAsync(p => p.Vigente))
            throw new InvalidOperationException("La ficha ya tiene un periodo de pertenencia vigente.");
        var ultimaBaja = await periodos.MaxAsync(p => p.FechaBaja);
        if (fecha < ultimaBaja)
            throw new ArgumentException("El alta debe ser igual o posterior a la última baja.");
        return db.NuevoPeriodo(org, titular, adulto, fecha, OrigenPertenencia.WebScout);
    }

    public static async Task<bool> CorregirAltaAsync(this WebScoutDbContext db, Guid org, Guid titular, bool adulto,
        DateOnly fecha, DateOnly? nacimiento = null)
    {
        ValidarFecha(fecha, nacimiento);
        var periodos = db.PeriodosDe(org, titular, adulto);
        var vigente = await periodos.SingleOrDefaultAsync(p => p.Vigente);
        var ultimaBaja = await periodos.MaxAsync(p => p.FechaBaja);
        if (fecha < ultimaBaja)
            throw new ArgumentException("El alta debe ser igual o posterior a la última baja.");
        if (vigente?.FechaAlta == fecha)
            return false;
        if (vigente is null)
            db.NuevoPeriodo(org, titular, adulto, fecha, OrigenPertenencia.WebScout);
        else
        {
            vigente.FechaAlta = fecha;
            vigente.OrigenAlta = OrigenPertenencia.WebScout;
        }
        return true;
    }

    public static async Task CerrarPeriodoAsync(this WebScoutDbContext db, Guid org, Guid titular, bool adulto,
        DateOnly fecha, string motivo, DateOnly? nacimiento = null)
    {
        ValidarFecha(fecha, nacimiento);
        if (string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length > 500)
            throw new ArgumentException("Indique el motivo de la baja con un máximo de 500 caracteres.");
        var periodos = db.PeriodosDe(org, titular, adulto);
        var vigente = await periodos.SingleOrDefaultAsync(p => p.Vigente);
        var ultimaBaja = await periodos.MaxAsync(p => p.FechaBaja);
        if (fecha < vigente?.FechaAlta || fecha < ultimaBaja)
            throw new ArgumentException("La baja debe ser igual o posterior al inicio del periodo de pertenencia.");
        if (vigente == null && adulto)
            throw new InvalidOperationException("La ficha no tiene una pertenencia vigente.");
        vigente ??= db.NuevoPeriodo(org, titular, adulto, null, OrigenPertenencia.Historico);
        vigente.Vigente = false;
        vigente.FechaBaja = fecha;
        vigente.MotivoBaja = motivo.Trim();
    }

    public static void AgregarEventoCenso(this WebScoutDbContext db, Guid org, Guid? actor, Guid titular,
        string tipo, string accion, DateOnly? efectiva = null, string origen = OrigenPertenencia.WebScout, string? detalles = null)
    {
        db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            OrganizacionId = org, UsuarioId = actor, RecursoId = titular.ToString(), TipoRecurso = tipo,
            Accion = accion, FechaEfectiva = efectiva, Origen = origen, Detalles = detalles
        });
    }
}
