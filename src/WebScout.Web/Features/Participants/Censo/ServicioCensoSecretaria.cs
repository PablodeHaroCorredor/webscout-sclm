using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebScout.Web.Features.Audit.Domain;
using WebScout.Web.Features.Identity.Domain;
using WebScout.Web.Features.Identity.Services;
using WebScout.Web.Features.Participants.Domain;
using WebScout.Web.Features.Participants.ImportarAsde;
using WebScout.Web.Features.Participants.Services;
using WebScout.Web.Infrastructure.Persistence;
using WebScout.Web.Infrastructure.Tenancy;

namespace WebScout.Web.Features.Participants.Censo;

public sealed record FilaCenso(Guid Id, string Nombre, RamaScout Rama, DateTime AltaUtc,
    bool Activo, DateOnly? Baja, string? MotivoBaja, string? NumeroSocio, DateOnly? AltaAsde, DateOnly? AltaEfectiva);

public sealed record AdultoCenso(Guid Id, string Nombre, string? Email, string? NumeroSocio, bool EsSecretaria,
    bool CuentaActiva, DateOnly? AltaAsde, DateOnly? AltaEfectiva, bool PertenenciaVigente);

public sealed record DetalleCenso(DatosEducandoEditables Datos, IReadOnlyList<TutelaEducando> Tutelas,
    IReadOnlyList<InscripcionRonda> Rondas, IReadOnlyList<ContactoTutorAsde> ContactosAsde);

public sealed record EventoCenso(string Accion, DateTime RegistradoUtc, DateOnly? FechaEfectiva, string Origen,
    string? Actor, string? Detalles);

public sealed record HistorialCenso(DateTime CreacionUtc, DateTime? ActualizacionUtc,
    IReadOnlyList<PeriodoPertenencia> Periodos, IReadOnlyList<EventoCenso> Eventos);

public enum OperacionPertenencia { RegistrarAlta, DarDeBaja, Reactivar }

public sealed class ServicioCensoSecretaria(
    WebScoutDbContext db,
    ITenantContext tenant,
    IServicioAlcanceSeccion servicioAlcance,
    IUsuarioActual usuarioActual)
{
    private const string NoDisponible = "El registro no está disponible.";
    private static readonly string[] EventosCenso = ["SocioAltaRegistrada", "SocioAltaCorregida", "SocioBaja", "SocioReactivado",
        "EducandoBaja", "EducandoReactivado", "EducandoDatosActualizados", "RamaDeRondaActualizada", "FichaCensoImportada",
        "FichaCensoActualizadaAsde", "TutelaActualizada", "NumeroSocioActualizado", "InvitacionTutorCreada", "InvitacionTutorAceptada"];

    public async Task<IReadOnlyList<FilaCenso>> ListarEducandosAsync(bool? activos, Guid? id = null)
    {
        await ExigirGestionAsync();
        return await db.Educandos.AsNoTracking()
            .Where(e => e.OrganizacionId == tenant.CurrentTenantId &&
                (activos == null || e.Activo == activos) && (id == null || e.Id == id))
            .OrderBy(e => e.Apellidos).ThenBy(e => e.Nombre)
            .Select(e => new FilaCenso(e.Id, e.Nombre + " " + e.Apellidos, e.RamaActual, e.FechaCreacionUtc,
                e.Activo, e.FechaBaja, e.MotivoBaja,
                db.NumerosSocioAsde.Where(n => n.EducandoId == e.Id).Select(n => n.Numero).FirstOrDefault(),
                db.RegistrosAsde.Where(r => r.EducandoId == e.Id).Select(r => (DateOnly?)r.FechaAlta).FirstOrDefault(),
                db.PeriodosPertenencia.Where(p => p.EducandoId == e.Id && p.Vigente == e.Activo)
                    .OrderByDescending(p => p.FechaBaja).ThenByDescending(p => p.FechaAlta).Select(p => p.FechaAlta).FirstOrDefault()))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<AdultoCenso>> ListarAdultosAsync(Guid? id = null)
    {
        await ExigirGestionAsync();
        return await db.Users.AsNoTracking().Where(u => u.OrganizacionId == tenant.CurrentTenantId &&
                (id == null || u.Id == id) && (u.Activo || db.RegistrosAsde.Any(r => r.AdultoId == u.Id)))
            .OrderBy(u => u.NombreCompleto)
            .Select(u => new AdultoCenso(u.Id, u.NombreCompleto, u.Email,
                db.NumerosSocioAsde.Where(n => n.AdultoId == u.Id).Select(n => n.Numero).FirstOrDefault(),
                db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == RolesScout.Secretaria)),
                u.Activo, db.RegistrosAsde.Where(r => r.AdultoId == u.Id).Select(r => (DateOnly?)r.FechaAlta).FirstOrDefault(),
                db.PeriodosPertenencia.Where(p => p.AdultoId == u.Id && p.Vigente).Select(p => p.FechaAlta).FirstOrDefault(),
                db.PeriodosPertenencia.Any(p => p.AdultoId == u.Id && p.Vigente)))
            .ToListAsync();
    }

    public async Task<DetalleCenso> ObtenerDetalleAsync(Guid id)
    {
        await ExigirGestionAsync();
        var datos = await db.Educandos.AsNoTracking()
            .Where(e => e.Id == id && e.OrganizacionId == tenant.CurrentTenantId)
            .Select(e => new DatosEducandoEditables(e.Nombre, e.Apellidos, e.FechaNacimiento, e.Dni, e.Sexo))
            .SingleOrDefaultAsync() ?? throw new KeyNotFoundException(NoDisponible);
        var tutelas = await db.TutelasEducandos.AsNoTracking().Where(t => t.EducandoId == id).ToListAsync();
        var rondas = await db.InscripcionesRonda.AsNoTracking().Where(r => r.EducandoId == id)
            .OrderByDescending(r => r.Ronda).ToListAsync();
        var contactos = await db.ContactosTutorAsde.AsNoTracking().Where(c => c.EducandoId == id)
            .OrderBy(c => c.Posicion).ToListAsync();
        return new DetalleCenso(datos, tutelas, rondas, contactos);
    }

    public async Task GuardarTutelaAsync(Guid educandoId, Guid tutorId, VinculoTutela vinculo,
        bool acceso, bool autorizacion, bool comunicaciones, int? posicionContacto = null)
    {
        await ExigirGestionAsync();
        if (!Enum.IsDefined(vinculo) || (autorizacion && !acceso))
        {
            throw new ArgumentException("Para autorizar actividades, el tutor necesita acceso al portal.");
        }

        var educando = await db.Educandos.SingleOrDefaultAsync(e => e.Id == educandoId && e.OrganizacionId == tenant.CurrentTenantId);
        if (educando == null
            || !await db.Users.AnyAsync(u => u.Id == tutorId && u.Activo && u.OrganizacionId == tenant.CurrentTenantId))
        {
            throw new KeyNotFoundException(NoDisponible);
        }

        ContactoTutorAsde? contacto = null;
        if (posicionContacto is int posicion)
        {
            contacto = await db.ContactosTutorAsde.SingleOrDefaultAsync(c => c.OrganizacionId == tenant.CurrentTenantId &&
                c.EducandoId == educandoId && c.Posicion == posicion) ?? throw new KeyNotFoundException(NoDisponible);
            if (contacto.TutorVinculadoId is Guid vinculado && vinculado != tutorId)
                throw new InvalidOperationException("El contacto ya está vinculado a otra cuenta.");
        }
        var tutela = await db.TutelasEducandos.SingleOrDefaultAsync(t => t.EducandoId == educandoId && t.TutorId == tutorId);
        if (tutela is null)
        {
            tutela = new TutelaEducando { EducandoId = educandoId, TutorId = tutorId, OrganizacionId = tenant.CurrentTenantId };
            db.TutelasEducandos.Add(tutela);
        }
        else if (tutela.Vinculo == vinculo && tutela.AccesoPortal == acceso &&
            tutela.AutorizaActividades == autorizacion && tutela.RecibeComunicaciones == comunicaciones &&
            (contacto == null || contacto.TutorVinculadoId == tutorId))
        {
            return;
        }
        tutela.Vinculo = vinculo;
        tutela.AccesoPortal = acceso;
        tutela.AutorizaActividades = autorizacion;
        tutela.RecibeComunicaciones = comunicaciones;
        if (contacto is not null) contacto.TutorVinculadoId = tutorId;

        if (acceso)
        {
            await CambiarRolAsync(tutorId, RolesScout.Familia, conceder: true);
            educando.TutorLegalId ??= tutorId;
        }
        educando.FechaActualizacionUtc = DateTime.UtcNow;
        await GuardarAsync("TutelaActualizada", nameof(Educando), educandoId);
    }

    public async Task<HistorialCenso> ObtenerHistorialAsync(Guid id, bool adulto)
    {
        await ExigirGestionAsync();
        var org = tenant.CurrentTenantId;
        var ficha = adulto
            ? await db.Users.AsNoTracking().Where(u => u.Id == id && u.OrganizacionId == org)
                .Select(u => new Fechas(u.FechaCreacionUtc, null)).SingleOrDefaultAsync()
            : await db.Educandos.AsNoTracking().Where(e => e.Id == id && e.OrganizacionId == org)
                .Select(e => new Fechas(e.FechaCreacionUtc, e.FechaActualizacionUtc)).SingleOrDefaultAsync();
        if (ficha == null) throw new KeyNotFoundException(NoDisponible);
        var periodos = await db.PeriodosDe(org, id, adulto).AsNoTracking().OrderByDescending(p => p.Vigente)
            .ThenByDescending(p => p.FechaAlta ?? p.FechaBaja).ToListAsync();
        var tipo = adulto ? nameof(UsuarioScout) : nameof(Educando);
        var clave = id.ToString();
        var eventos = await db.RegistrosAuditoria.AsNoTracking().Where(a => a.OrganizacionId == org &&
                a.TipoRecurso == tipo && a.RecursoId == clave && EventosCenso.Contains(a.Accion))
            .OrderByDescending(a => a.FechaCreacionUtc)
            .Select(a => new EventoCenso(a.Accion, a.FechaCreacionUtc, a.FechaEfectiva, a.Origen ?? OrigenPertenencia.WebScout,
                db.Users.Where(u => u.Id == a.UsuarioId && u.OrganizacionId == org).Select(u => u.NombreCompleto).FirstOrDefault(),
                a.Detalles)).ToListAsync();
        return new(ficha.Creacion, eventos.Count == 0 ? ficha.Actualizacion :
            new[] { ficha.Actualizacion, eventos[0].RegistradoUtc }.Max(), periodos, eventos);
    }

    public async Task GestionarPertenenciaAsync(Guid id, bool adulto, OperacionPertenencia operacion, DateOnly fecha, string? motivo = null)
    {
        await ExigirGestionAsync();
        var org = tenant.CurrentTenantId;
        var educando = adulto ? null : await db.Educandos.SingleOrDefaultAsync(e => e.Id == id && e.OrganizacionId == org);
        if (adulto ? !await db.Users.AnyAsync(u => u.Id == id && u.OrganizacionId == org) : educando == null)
            throw new KeyNotFoundException(NoDisponible);
        var nacimiento = educando?.FechaNacimiento;
        string accion;
        switch (operacion)
        {
            case OperacionPertenencia.RegistrarAlta when educando?.Activo != false:
                var existe = await db.PeriodosDe(org, id, adulto).AnyAsync(p => p.Vigente && p.FechaAlta.HasValue);
                if (!await db.CorregirAltaAsync(org, id, adulto, fecha, nacimiento)) return;
                accion = existe ? "SocioAltaCorregida" : "SocioAltaRegistrada";
                break;
            case OperacionPertenencia.DarDeBaja when educando?.Activo != false:
                await db.CerrarPeriodoAsync(org, id, adulto, fecha, motivo ?? "", nacimiento);
                if (educando is not null)
                {
                    educando.Activo = false;
                    educando.FechaBaja = fecha;
                    educando.MotivoBaja = motivo!.Trim();
                }
                accion = "SocioBaja";
                break;
            case OperacionPertenencia.Reactivar when educando?.Activo != true:
                await db.AbrirPeriodoAsync(org, id, adulto, fecha, nacimiento);
                if (educando is not null)
                {
                    educando.Activo = true;
                    educando.FechaBaja = null;
                    educando.MotivoBaja = null;
                }
                accion = "SocioReactivado";
                break;
            default:
                throw new InvalidOperationException("La operación no corresponde al estado actual de la ficha.");
        }
        if (educando is not null) educando.FechaActualizacionUtc = DateTime.UtcNow;
        try { await GuardarAsync(accion, adulto ? nameof(UsuarioScout) : nameof(Educando), id, fecha); }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException ||
            ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new InvalidOperationException("La pertenencia cambió en otra sesión. Vuelva a abrir la ficha.", ex);
        }
    }

    public async Task GuardarNumeroAsync(Guid titular, bool esAdulto, string? numero)
    {
        await ExigirGestionAsync();
        var organizacion = tenant.CurrentTenantId;
        var existe = esAdulto
            ? await db.Users.AnyAsync(u => u.Id == titular && u.OrganizacionId == organizacion)
            : await db.Educandos.AnyAsync(e => e.Id == titular && e.OrganizacionId == organizacion);
        if (!existe)
        {
            throw new KeyNotFoundException(NoDisponible);
        }

        numero = string.IsNullOrWhiteSpace(numero) ? null : numero.Trim().ToUpperInvariant();
        if (numero?.Length > 50)
        {
            throw new ArgumentException("El número de socio admite hasta 50 caracteres.");
        }

        var registro = await db.NumerosSocioAsde.SingleOrDefaultAsync(n => n.OrganizacionId == organizacion &&
            (esAdulto ? n.AdultoId == titular : n.EducandoId == titular));
        if (registro?.Numero == numero)
        {
            return;
        }

        if (numero is null)
        {
            db.NumerosSocioAsde.Remove(registro!);
        }
        else if (registro is null)
        {
            db.NumerosSocioAsde.Add(new NumeroSocioAsde
            {
                OrganizacionId = organizacion, Numero = numero,
                AdultoId = esAdulto ? titular : null, EducandoId = esAdulto ? null : titular
            });
        }
        else
        {
            registro.Numero = numero;
        }

        try
        {
            await GuardarAsync("NumeroSocioActualizado", esAdulto ? nameof(UsuarioScout) : nameof(Educando), titular);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new InvalidOperationException("El número de socio ya está asignado o se modificó el titular simultáneamente.", ex);
        }
    }

    public async Task ConfigurarSecretariaAsync(Guid cuenta, bool conceder)
    {
        await ExigirGestionAsync(soloCoordinacion: true);
        if (!await db.Users.AnyAsync(u => u.Id == cuenta && u.OrganizacionId == tenant.CurrentTenantId && u.Activo))
        {
            throw new KeyNotFoundException(NoDisponible);
        }
        await CambiarRolAsync(cuenta, RolesScout.Secretaria, conceder);
        await GuardarAsync(conceder ? "SecretariaNombrada" : "SecretariaRevocada", nameof(UsuarioScout), cuenta);
    }

    public async Task RegistrarRamaDeRondaActivaAsync(Guid educandoId, RamaScout rama)
    {
        await ExigirGestionAsync();
        if (!Enum.IsDefined(rama) || rama == RamaScout.Ninguna)
        {
            throw new ArgumentException("Seleccione una rama scout.");
        }

        var organizacion = tenant.CurrentTenantId;
        var educando = await db.Educandos.SingleOrDefaultAsync(e => e.Id == educandoId && e.Activo && e.OrganizacionId == organizacion)
            ?? throw new KeyNotFoundException(NoDisponible);
        var nombreRonda = await db.ObtenerRondaActivaAsync(organizacion);
        var inscripcion = await db.InscripcionesRonda.SingleOrDefaultAsync(r => r.EducandoId == educandoId && r.Ronda == nombreRonda);
        if (inscripcion?.Rama == rama && educando.RamaActual == rama) return;
        var anterior = educando.RamaActual;
        if (inscripcion is null)
        {
            inscripcion = new InscripcionRonda { EducandoId = educandoId, OrganizacionId = organizacion, Ronda = nombreRonda };
            db.InscripcionesRonda.Add(inscripcion);
        }
        inscripcion.Rama = rama;
        educando.RamaActual = rama;
        educando.FechaActualizacionUtc = DateTime.UtcNow;
        await GuardarAsync("RamaDeRondaActualizada", nameof(Educando), educandoId,
            detalles: $"{nombreRonda}. {anterior.ObtenerNombre()} → {rama.ObtenerNombre()}.");
    }

    private async Task CambiarRolAsync(Guid usuarioId, string rol, bool conceder)
    {
        var rolId = await db.Roles.Where(r => r.Name == rol).Select(r => r.Id).SingleAsync();
        var asignacion = await db.UserRoles.FindAsync(usuarioId, rolId);
        if (conceder && asignacion is null)
        {
            db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = usuarioId, RoleId = rolId });
        }
        else if (!conceder && asignacion is not null)
        {
            db.UserRoles.Remove(asignacion);
        }
    }

    private async Task ExigirGestionAsync(bool soloCoordinacion = false)
    {
        var alcance = await servicioAlcance.ObtenerAlcanceAsync();
        if (tenant.CurrentTenantId == Guid.Empty || (soloCoordinacion ? !alcance.EsGlobal : !alcance.GestionaCensoAdministrativo))
        {
            throw new KeyNotFoundException(NoDisponible);
        }
    }

    private async Task GuardarAsync(string accion, string tipo, Guid id, DateOnly? fecha = null, string? detalles = null)
    {
        db.AgregarEventoCenso(tenant.CurrentTenantId, await usuarioActual.ObtenerIdAsync(), id, tipo, accion, fecha, detalles: detalles);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private sealed record Fechas(DateTime Creacion, DateTime? Actualizacion);
}
