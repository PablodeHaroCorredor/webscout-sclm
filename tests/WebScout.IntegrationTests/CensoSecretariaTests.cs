using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using WebScout.Web.Features.Activities.Domain;
using WebScout.Web.Features.Administration.Domain;
using WebScout.Web.Features.Admissions.Domain;
using WebScout.Web.Features.Admissions.Services;
using WebScout.Web.Features.Audit.Services;
using WebScout.Web.Features.Dossier.Services;
using WebScout.Web.Features.Identity.Domain;
using WebScout.Web.Features.Identity.Services;
using WebScout.Web.Features.Inscriptions.Services;
using WebScout.Web.Features.Participants.Censo;
using WebScout.Web.Features.Participants.Domain;
using WebScout.Web.Features.Participants.Services;
using WebScout.Web.Infrastructure.Outbox.Services;
using WebScout.Web.Infrastructure.Persistence;
using WebScout.Web.Infrastructure.Tenancy;
using Xunit;

namespace WebScout.IntegrationTests;

public sealed class CensoSecretariaTests : IDisposable
{
    private const string MigracionAnterior = "20261124093806_Paso15AsignacionesSeccion";
    private readonly BaseDatosPostgresPruebas _base = BaseDatosPostgresPruebas.Crear();
    private readonly Guid _org = Guid.NewGuid();
    private readonly Guid _otroGrupo = Guid.NewGuid();

    [Fact]
    public async Task Migracion_ConservaTutorRamaYBajaRegistrada()
    {
        var tutor = Guid.NewGuid();
        var educando = Guid.NewGuid();
        var baja = Guid.NewGuid();
        var evento = Guid.NewGuid();
        using var db = new WebScoutDbContext(_base.Opciones, Tenant(_org));
        await db.GetService<IMigrator>().MigrateAsync(MigracionAnterior);
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "AspNetUsers" ("Id", "OrganizacionId", "NombreCompleto", "Activo", "RamaAsignada", "FechaCreacionUtc",
                "EmailConfirmed", "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
            VALUES ({tutor}, {_org}, 'Tutor sintético', TRUE, 0, now(), FALSE, FALSE, FALSE, FALSE, 0);

            INSERT INTO "Educandos" ("Id", "OrganizacionId", "TutorLegalId", "Nombre", "Apellidos", "FechaNacimiento", "RamaActual", "Activo", "FechaCreacionUtc")
            VALUES ({educando}, {_org}, {tutor}, 'Educando', 'De prueba', '2015-01-01', {(int)RamaScout.Manada}, TRUE, now()),
                   ({baja}, {_org}, {tutor}, 'Baja', 'De prueba', '2015-01-01', {(int)RamaScout.Tropa}, FALSE, now());

            INSERT INTO "RegistrosAuditoria" ("Id", "OrganizacionId", "Accion", "TipoRecurso", "RecursoId", "Detalles", "FechaCreacionUtc")
            VALUES ({evento}, {_org}, 'EducandoBaja', 'Educando', {baja.ToString()}, 'Rama: Tropa. Motivo: Traslado', '2026-11-20 12:00:00Z');
            """);

        await db.Database.MigrateAsync();

        var usuario = new UsuarioActualFijo(tutor);
        var familias = new ServicioEducandos(db, new ServicioAlcanceSeccion(db, usuario), usuario);
        Assert.Equal(educando, Assert.Single(await familias.ObtenerPorTutorAsync(tutor)).Id);
        Assert.True(await db.TutelasEducandos.AnyAsync(t => t.EducandoId == educando && t.TutorId == tutor && t.AutorizaActividades));
        Assert.Equal(RamaScout.Manada, (await db.InscripcionesRonda.SingleAsync()).Rama);
        var antiguo = await db.Educandos.SingleAsync(e => e.Id == baja);
        Assert.Equal(new DateOnly(2026, 11, 20), antiguo.FechaBaja);
        Assert.Equal("Traslado", antiguo.MotivoBaja);
    }

    [Fact]
    public async Task Secretaria_GestionaCensoSinSalud_YRevocacionSurteEfecto()
    {
        using var db = new WebScoutDbContext(_base.Opciones, Tenant(_org));
        var secretaria = await CrearCuentaAsync(db, _org, RolesScout.Secretaria);
        var coordinador = await CrearCuentaAsync(db, _org, RolesScout.Coordinacion);
        var tutor = await CrearCuentaAsync(db, _org);
        var id = await CrearEducandoAsync(db, _org, tutor);
        var identidad = new UsuarioActualFijo(secretaria);
        var alcance = new ServicioAlcanceSeccion(db, identidad);
        var censo = new ServicioCensoSecretaria(db, Tenant(_org), alcance, identidad);
        var alcanceReal = await alcance.ObtenerAlcanceAsync();
        Assert.True(alcanceReal.GestionaCensoAdministrativo);
        Assert.False(alcanceReal.TieneAccesoKraal);
        Assert.Equal(id, Assert.Single(await censo.ListarEducandosAsync(true)).Id);

        var salud = new ServicioEducandos(db, alcance, identidad);
        Assert.Null(await salud.ObtenerPorIdAsync(id));
        Assert.Empty(await salud.ObtenerPorTutorAsync(tutor));
        var ficha = await db.FichasMedicas.AsNoTracking().SingleAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => salud.ActualizarFichaMedicaAsync(ficha));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => censo.ConfigurarSecretariaAsync(tutor, true));

        var auditoria = new ServicioAuditoria(db, Tenant(_org), new HttpContextAccessor(), NullLogger<ServicioAuditoria>.Instance);
        var gestion = new ServicioGestionSeccion(db, alcance, identidad);
        await gestion.DarDeBajaAsync(id, "Traslado");
        var baja = Assert.Single(await censo.ListarEducandosAsync(false));
        Assert.NotNull(baja.Baja);
        Assert.Equal("Traslado", baja.MotivoBaja);

        using var otraPeticion = new WebScoutDbContext(_base.Opciones, Tenant(_org));
        var identidadCoordinacion = new UsuarioActualFijo(coordinador);
        var administracion = new ServicioCensoSecretaria(otraPeticion, Tenant(_org),
            new ServicioAlcanceSeccion(otraPeticion, identidadCoordinacion), identidadCoordinacion);
        await administracion.ConfigurarSecretariaAsync(secretaria, false);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => censo.ListarEducandosAsync(false));
        await Assert.ThrowsAsync<InvalidOperationException>(() => gestion.ReactivarAsync(id));
    }

    [Fact]
    public async Task TutoresYNumeroDeSocio_QuedanDentroDelGrupo()
    {
        using var db = new WebScoutDbContext(_base.Opciones, Tenant(_org));
        using var ajeno = new WebScoutDbContext(_base.Opciones, Tenant(_otroGrupo));
        var tutor = await CrearCuentaAsync(db, _org);
        var segundo = await CrearCuentaAsync(db, _org);
        var tutorAjeno = await CrearCuentaAsync(ajeno, _otroGrupo);
        var id = await CrearEducandoAsync(db, _org, tutor);
        var otroId = await CrearEducandoAsync(ajeno, _otroGrupo, tutorAjeno);
        var censo = new ServicioCensoSecretaria(db, Tenant(_org), AlcanceFijo.Global, new UsuarioActualFijo(null));
        var censoAjeno = new ServicioCensoSecretaria(ajeno, Tenant(_otroGrupo), AlcanceFijo.Global, new UsuarioActualFijo(null));

        await Assert.ThrowsAsync<KeyNotFoundException>(() => censo.GuardarTutelaAsync(id, tutorAjeno, VinculoTutela.TutorLegal, true, true, true));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => censo.ObtenerDetalleAsync(otroId));
        await CrearRolAsync(db, RolesScout.Familia);
        await censo.GuardarTutelaAsync(id, segundo, VinculoTutela.Padre, true, false, false);
        var familias = new ServicioEducandos(db, AlcanceFijo.Global, new UsuarioActualFijo(segundo));
        Assert.Equal(id, Assert.Single(await familias.ObtenerPorTutorAsync(segundo)).Id);
        await censo.GuardarTutelaAsync(id, segundo, VinculoTutela.Padre, false, false, true);
        Assert.Empty(await familias.ObtenerPorTutorAsync(segundo));
        Assert.True((await censo.ObtenerDetalleAsync(id)).Tutelas.Single(t => t.TutorId == segundo).RecibeComunicaciones);

        await censo.GuardarNumeroAsync(id, false, "prueba-001");
        await Assert.ThrowsAsync<InvalidOperationException>(() => censo.GuardarNumeroAsync(segundo, true, "PRUEBA-001"));
        await censoAjeno.GuardarNumeroAsync(otroId, false, "PRUEBA-001");
        Assert.Equal("PRUEBA-001", Assert.Single(await censoAjeno.ListarEducandosAsync(true)).NumeroSocio);
    }

    [Fact]
    public async Task Secretaria_IncorporaUnaAdmisionPeroNoPuedeAbrirSuDossier()
    {
        var tenant = Tenant(_org);
        using var db = new WebScoutDbContext(_base.Opciones, tenant);
        var secretaria = await CrearCuentaAsync(db, _org, RolesScout.Secretaria);
        await CrearRolAsync(db, RolesScout.Familia);
        var identidad = new UsuarioActualFijo(secretaria);
        var alcance = new ServicioAlcanceSeccion(db, identidad);
        var actividad = new ActividadScout { Titulo = "Salida sintética", Lugar = "Lugar de prueba" };
        var solicitud = new SolicitudAdmision
        {
            NombreEducando = "Nuevo", ApellidosEducando = "Educando sintético", FechaNacimiento = new DateOnly(2015, 1, 1),
            RamaSugerida = RamaScout.Manada, NombreTutor = "Tutor sintético", EmailTutor = "tutor@example.org",
            TelefonoTutor = "000000000", ConsentimientoPrivacidad = true
        };
        db.Actividades.Add(actividad);
        db.SolicitudesAdmision.Add(solicitud);
        await db.SaveChangesAsync();

        var outbox = new ServicioOutbox(db, new FakeServicioEmail(), NullLogger<ServicioOutbox>.Instance);
        var admisiones = new ServicioAdmisiones(db, tenant, outbox, NullLogger<ServicioAdmisiones>.Instance, alcance);
        Assert.Equal(solicitud.Id, Assert.Single(await admisiones.ObtenerSolicitudesAsync()).Id);
        var educando = await admisiones.ConvertirSolicitudEnEducandoAsync(solicitud.Id, RamaScout.Manada, null, secretaria);
        var censo = new ServicioCensoSecretaria(db, tenant, alcance, identidad);
        Assert.Equal(educando.Id, Assert.Single(await censo.ListarEducandosAsync(true)).Id);
        Assert.Equal(RamaScout.Manada, Assert.Single((await censo.ObtenerDetalleAsync(educando.Id)).Rondas).Rama);
        var dossier = new ServicioDossierAsistencia(db, tenant, NullLogger<ServicioDossierAsistencia>.Instance, alcance);
        await Assert.ThrowsAsync<InvalidOperationException>(() => dossier.ObtenerDossierActividadAsync(actividad.Id));
    }

    [Fact]
    public async Task Tutela_SeparaAccesoDeAutorizacion_YRondaNuevaConservaLaAnterior()
    {
        var tenant = Tenant(_org);
        using var db = new WebScoutDbContext(_base.Opciones, tenant);
        var tutor = await CrearCuentaAsync(db, _org, RolesScout.Familia);
        var segundo = await CrearCuentaAsync(db, _org);
        var educandoId = await CrearEducandoAsync(db, _org, tutor);
        var censo = new ServicioCensoSecretaria(db, tenant, AlcanceFijo.Global, new UsuarioActualFijo(null));
        var primera = Assert.Single((await censo.ObtenerDetalleAsync(educandoId)).Rondas).Ronda;
        db.ConfiguracionesGrupo.Add(new ConfiguracionGrupo { RondaSolarActiva = "2027/2028" });
        await db.SaveChangesAsync();
        await censo.RegistrarRamaDeRondaActivaAsync(educandoId, RamaScout.Tropa);
        var detalle = await censo.ObtenerDetalleAsync(educandoId);
        Assert.Contains(detalle.Rondas, r => r.Ronda == primera && r.Rama == RamaScout.Manada);
        Assert.Contains(detalle.Rondas, r => r.Ronda == "2027/2028" && r.Rama == RamaScout.Tropa);

        var actividad = new ActividadScout { Titulo = "Salida de prueba", Lugar = "Lugar sintético", Estado = EstadoActividad.Publicada };
        db.Actividades.Add(actividad);
        await db.SaveChangesAsync();
        var identidad = new UsuarioActualFijo(segundo);
        var inscripciones = new ServicioInscripciones(db, tenant, new FakeAlmacenamientoJustificantes(),
            NullLogger<ServicioInscripciones>.Instance, new ServicioAlcanceSeccion(db, identidad), usuarioActual: identidad);
        await censo.GuardarTutelaAsync(educandoId, segundo, VinculoTutela.Padre, acceso: true, autorizacion: false, comunicaciones: false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => inscripciones.InscribirEducandoAsync(actividad.Id, educandoId, segundo));
        await censo.GuardarTutelaAsync(educandoId, segundo, VinculoTutela.Padre, acceso: true, autorizacion: true, comunicaciones: false);
        var inscripcion = await inscripciones.InscribirEducandoAsync(actividad.Id, educandoId, segundo);
        Assert.Equal(segundo, inscripcion.TutorLegalId);
        await censo.GuardarTutelaAsync(educandoId, segundo, VinculoTutela.Padre, acceso: false, autorizacion: false, comunicaciones: false);
        Assert.Empty(await inscripciones.ObtenerInscripcionesFamiliaAsync(segundo));
        await Assert.ThrowsAsync<InvalidOperationException>(() => inscripciones.CancelarInscripcionAsync(inscripcion.Id, segundo));
    }

    public void Dispose() => _base.Dispose();

    private static TenantContext Tenant(Guid org)
    {
        var tenant = new TenantContext();
        tenant.SetTenant(org, "grupo-pruebas", "Grupo sintético", 1);
        return tenant;
    }

    private static async Task<Guid> CrearCuentaAsync(WebScoutDbContext db, Guid org, string? rol = null)
    {
        var usuario = new UsuarioScout { Id = Guid.NewGuid(), NombreCompleto = "Cuenta sintética", OrganizacionId = org };
        db.Users.Add(usuario);
        if (rol is not null)
        {
            var rolId = await CrearRolAsync(db, rol);
            db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = usuario.Id, RoleId = rolId });
        }
        await db.SaveChangesAsync();
        return usuario.Id;
    }

    private static async Task<Guid> CrearRolAsync(WebScoutDbContext db, string rol)
    {
        var entidad = new RolScout(rol) { Id = Guid.NewGuid(), NormalizedName = rol.ToUpperInvariant() };
        db.Roles.Add(entidad);
        await db.SaveChangesAsync();
        return entidad.Id;
    }

    private static async Task<Guid> CrearEducandoAsync(WebScoutDbContext db, Guid org, Guid tutor)
    {
        var educando = new Educando
        {
            OrganizacionId = org, TutorLegalId = tutor, Nombre = "Educando", Apellidos = "Sintético",
            FechaNacimiento = new DateOnly(2015, 1, 1), RamaActual = RamaScout.Manada
        };
        var servicio = new ServicioEducandos(db, AlcanceFijo.Global);
        await servicio.CrearEducandoAsync(educando, new FichaMedica { NumeroSeguridadSocial = "TEST", TelefonoEmergenciaPrincipal = "000000000" });
        return educando.Id;
    }
}
