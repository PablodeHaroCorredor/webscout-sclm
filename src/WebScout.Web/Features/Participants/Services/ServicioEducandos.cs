using Microsoft.EntityFrameworkCore;
using WebScout.Web.Features.Identity.Domain;
using WebScout.Web.Features.Identity.Services;
using WebScout.Web.Features.Participants.Domain;
using WebScout.Web.Infrastructure.Persistence;

namespace WebScout.Web.Features.Participants.Services;

/// <summary>
/// Implementación del servicio de dominio de educandos y expedientes sanitarios.
/// </summary>
public class ServicioEducandos : IServicioEducandos, IParticipantService
{
    private readonly WebScoutDbContext _db;
    private readonly IServicioAlcanceSeccion _alcance;
    private readonly IUsuarioActual? _usuarioActual;

    public ServicioEducandos(WebScoutDbContext db, IServicioAlcanceSeccion alcance, IUsuarioActual? usuarioActual = null)
    {
        _db = db;
        _alcance = alcance;
        _usuarioActual = usuarioActual;
    }

    public async Task<List<Educando>> ObtenerPorTutorAsync(Guid tutorLegalId)
    {
        if (_usuarioActual is not null && await _usuarioActual.ObtenerIdAsync() != tutorLegalId)
        {
            return [];
        }

        return await _db.Educandos
            .Include(e => e.FichaMedica)
            .Include(e => e.Tutelas.Where(t => t.TutorId == tutorLegalId))
            .Where(e => e.Activo && e.Tutelas.Any(t => t.TutorId == tutorLegalId && t.AccesoPortal))
            .OrderBy(e => e.FechaNacimiento)
            .ToListAsync();
    }

    /// <summary>Censo de una rama. Sin alcance sobre esa rama devuelve una lista vacía.</summary>
    public async Task<List<Educando>> ObtenerPorRamaAsync(RamaScout rama)
    {
        var alcance = await _alcance.ObtenerAlcanceAsync();
        if (!alcance.PuedeVer(rama))
        {
            return [];
        }

        return await _db.Educandos
            .Include(e => e.FichaMedica)
            .Include(e => e.TutorLegal)
            .Where(e => e.RamaActual == rama && e.Activo)
            .OrderBy(e => e.Apellidos)
            .ThenBy(e => e.Nombre)
            .ToListAsync();
    }

    /// <summary>
    /// Censo visible para el usuario actual: todas las ramas con alcance global,
    /// solo la propia para un Scouter o Coordinador de sección, nada sin alcance de Kraal.
    /// </summary>
    public async Task<List<Educando>> ObtenerTodosDelTenantAsync()
    {
        var alcance = await _alcance.ObtenerAlcanceAsync();
        if (!alcance.TieneAccesoKraal)
        {
            return [];
        }

        var consulta = _db.Educandos
            .Include(e => e.FichaMedica)
            .Include(e => e.TutorLegal)
            .Where(e => e.Activo);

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

    public async Task<Educando?> ObtenerPorIdAsync(Guid educandoId)
    {
        if (!await PuedeLeerFichaAsync(educandoId))
        {
            return null;
        }

        return await _db.Educandos
            .Include(e => e.FichaMedica)
            .Include(e => e.TutorLegal)
            .FirstOrDefaultAsync(e => e.Id == educandoId);
    }

    public async Task<Educando> CrearEducandoAsync(Educando educando, FichaMedica fichaMedica)
    {
        if (_usuarioActual is not null && await _usuarioActual.ObtenerIdAsync() != educando.TutorLegalId)
        {
            throw new InvalidOperationException("El educando no está disponible.");
        }

        await _db.RegistrarRondaInicialAsync(educando);
        fichaMedica.Id = Guid.NewGuid();
        fichaMedica.EducandoId = educando.Id;
        educando.FichaMedica = fichaMedica;

        _db.Educandos.Add(educando);
        var fechaAlta = PertenenciaDelCenso.HoyEnEspana();
        _db.NuevoPeriodo(educando.OrganizacionId, educando.Id, false, fechaAlta, OrigenPertenencia.WebScout);
        _db.AgregarEventoCenso(educando.OrganizacionId, _usuarioActual is null ? null : await _usuarioActual.ObtenerIdAsync(),
            educando.Id, nameof(Educando), "SocioAltaRegistrada", fechaAlta);
        await _db.SaveChangesAsync();
        return educando;
    }

    public async Task ActualizarEducandoAsync(Educando educando)
    {
        if (_usuarioActual is not null)
        {
            var id = await _usuarioActual.ObtenerIdAsync();
            if (!await TieneAccesoFamiliarAsync(educando.Id, id))
            {
                throw new InvalidOperationException("El educando no está disponible.");
            }

            var datos = new DatosEducandoEditables(educando.Nombre, educando.Apellidos,
                educando.FechaNacimiento, educando.Dni, educando.Sexo);
            ServicioGestionSeccion.Validar(datos);
            var actual = await _db.Educandos.SingleAsync(e => e.Id == educando.Id);
            actual.Nombre = datos.Nombre.Trim();
            actual.Apellidos = datos.Apellidos.Trim();
            actual.FechaNacimiento = datos.FechaNacimiento;
            actual.Dni = datos.Dni?.Trim();
            actual.Sexo = datos.Sexo?.Trim();
            actual.FechaActualizacionUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return;
        }

        educando.FechaActualizacionUtc = DateTime.UtcNow;
        _db.Educandos.Update(educando);
        await _db.SaveChangesAsync();
    }

    public async Task ActualizarFichaMedicaAsync(FichaMedica fichaMedica)
    {
        if (_usuarioActual is not null)
        {
            var usuarioId = await _usuarioActual.ObtenerIdAsync();
            if (!await TieneAccesoFamiliarAsync(fichaMedica.EducandoId, usuarioId))
            {
                throw new InvalidOperationException("No se encontró la ficha médica.");
            }

            var existente = await _db.FichasMedicas.AsNoTracking()
                .Where(f => f.EducandoId == fichaMedica.EducandoId)
                .Select(f => (Guid?)f.Id).SingleOrDefaultAsync();
            if (existente == null)
            {
                fichaMedica.Id = Guid.NewGuid();
                fichaMedica.OrganizacionId = await _db.Educandos.Where(e => e.Id == fichaMedica.EducandoId)
                    .Select(e => e.OrganizacionId).SingleAsync();
                fichaMedica.UltimaActualizacionUtc = DateTime.UtcNow;
                _db.FichasMedicas.Add(fichaMedica);
                await _db.SaveChangesAsync();
                return;
            }
            if (existente != fichaMedica.Id)
            {
                throw new InvalidOperationException("La ficha médica cambió. Vuelva a abrirla.");
            }
        }

        fichaMedica.UltimaActualizacionUtc = DateTime.UtcNow;
        _db.FichasMedicas.Update(fichaMedica);
        await _db.SaveChangesAsync();
    }

    private async Task<bool> PuedeLeerFichaAsync(Guid educandoId)
    {
        if (_usuarioActual is null || await TieneAccesoFamiliarAsync(educandoId, await _usuarioActual.ObtenerIdAsync()))
        {
            return true;
        }

        var alcance = await _alcance.ObtenerAlcanceAsync();
        var rama = await _db.Educandos.Where(e => e.Id == educandoId)
            .Select(e => (RamaScout?)e.RamaActual).SingleOrDefaultAsync();
        return rama is { } actual && alcance.PuedeVer(actual);
    }

    private Task<bool> TieneAccesoFamiliarAsync(Guid educandoId, Guid? usuarioId) =>
        _db.Educandos.AnyAsync(e => e.Id == educandoId && e.Activo &&
            e.Tutelas.Any(t => t.TutorId == usuarioId && t.AccesoPortal));

    // Métodos retrocompatibles para IParticipantService
    public async Task<List<ScoutParticipant>> GetParticipantsByGuardianAsync(Guid guardianId)
    {
        var list = await ObtenerPorTutorAsync(guardianId);
        return list.Cast<ScoutParticipant>().ToList();
    }

    public async Task<List<ScoutParticipant>> GetParticipantsByBranchAsync(ScoutBranch branch)
    {
        var list = await ObtenerPorRamaAsync((RamaScout)(int)branch);
        return list.Cast<ScoutParticipant>().ToList();
    }

    public async Task<ScoutParticipant?> GetParticipantByIdAsync(Guid participantId)
    {
        var item = await ObtenerPorIdAsync(participantId);
        return (ScoutParticipant?)item;
    }

    public async Task<ScoutParticipant> CreateParticipantAsync(ScoutParticipant participant, ParticipantHealthRecord healthRecord)
    {
        var created = await CrearEducandoAsync(participant, healthRecord);
        return (ScoutParticipant)created;
    }

    public Task UpdateParticipantAsync(ScoutParticipant participant) => ActualizarEducandoAsync(participant);

    public Task UpdateHealthRecordAsync(ParticipantHealthRecord healthRecord) => ActualizarFichaMedicaAsync(healthRecord);
}

/// <summary>
/// Alias retrocompatible de transición para ServicioEducandos.
/// </summary>
public class ParticipantService : ServicioEducandos
{
    public ParticipantService(WebScoutDbContext db, IServicioAlcanceSeccion alcance) : base(db, alcance)
    {
    }
}
