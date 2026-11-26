using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using WebScout.Web.Features.Identity;
using WebScout.Web.Features.Identity.Domain;
using WebScout.Web.Features.Identity.Services;
using WebScout.Web.Features.Participants.Censo;
using WebScout.Web.Features.Participants.Domain;
using WebScout.Web.Features.Participants.ImportarAsde;
using WebScout.Web.Features.Participants.Tutores;
using WebScout.Web.Infrastructure.Outbox.Services;
using WebScout.Web.Infrastructure.Persistence;
using WebScout.Web.Infrastructure.Tenancy;
using Xunit;

namespace WebScout.IntegrationTests;

public sealed class PertenenciaEInvitacionTests : IDisposable
{
    private readonly BaseDatosPostgresPruebas _base = BaseDatosPostgresPruebas.Crear();
    private readonly Guid _org = Guid.NewGuid();
    private readonly Guid _actor = Guid.NewGuid();

    [Fact]
    public async Task MigracionCreaPeriodosConLasFechasYaImportadasEnAsde()
    {
        var tenant = Tenant(_org, "historial");
        await using var db = new WebScoutDbContext(_base.Opciones, tenant);
        await db.GetService<IMigrator>().MigrateAsync("20261125113718_Paso17ImportacionCensoAsde");
        var adulto = Guid.NewGuid();
        var educando = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "AspNetUsers" ("Id", "OrganizacionId", "NombreCompleto", "Activo", "RamaAsignada", "FechaCreacionUtc",
                "EmailConfirmed", "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
            VALUES ({adulto}, {_org}, 'Adulto sintético', FALSE, 0, now(), FALSE, FALSE, FALSE, FALSE, 0);
            INSERT INTO "Educandos" ("Id", "OrganizacionId", "Nombre", "Apellidos", "FechaNacimiento", "RamaActual", "Activo", "FechaCreacionUtc")
            VALUES ({educando}, {_org}, 'Educando', 'Sintético', '2015-01-01', 2, TRUE, now());
            INSERT INTO "RegistrosAsde" ("OrganizacionId", "PersonaId", "MembresiaId", "EducandoId", "AdultoId", "FechaAlta")
            VALUES ({_org}, {Guid.NewGuid()}, {Guid.NewGuid()}, {educando}, NULL, '2024-09-18'),
                   ({_org}, {Guid.NewGuid()}, {Guid.NewGuid()}, NULL, {adulto}, '2022-10-01');
            """);
        await db.Database.MigrateAsync();
        var periodos = await db.PeriodosPertenencia.ToListAsync();
        Assert.Equal(2, periodos.Count);
        Assert.Equal(new DateOnly(2024, 9, 18), Assert.Single(periodos, r => r.EducandoId == educando).FechaAlta);
        Assert.Equal(new DateOnly(2022, 10, 1), Assert.Single(periodos, r => r.AdultoId == adulto).FechaAlta);
        Assert.All(periodos, p => { Assert.Equal("ASDE", p.OrigenAlta); Assert.True(p.Vigente); });
        Assert.False((await db.Users.SingleAsync()).Activo);
    }

    [Fact]
    public async Task BajaYReactivacionConservanPeriodosFechasEfectivasYActor()
    {
        var tenant = Tenant(_org, "historial");
        await using var db = new WebScoutDbContext(_base.Opciones, tenant);
        var educando = new Educando { OrganizacionId = _org, Nombre = "Ficha", Apellidos = "Sintética",
            FechaNacimiento = new DateOnly(2015, 1, 1), RamaActual = RamaScout.Tropa };
        db.Educandos.Add(educando);
        db.Users.Add(new UsuarioScout { OrganizacionId = _org, Id = _actor, NombreCompleto = "Secretaría de pruebas" });
        await db.SaveChangesAsync();

        var censo = new ServicioCensoSecretaria(db, tenant, AlcanceFijo.Global, new UsuarioActualFijo(_actor));
        var alta = new DateOnly(2024, 10, 1);
        var baja = new DateOnly(2025, 1, 10);
        var regreso = new DateOnly(2025, 2, 1);
        await censo.GestionarPertenenciaAsync(educando.Id, false, OperacionPertenencia.RegistrarAlta, alta);
        await Assert.ThrowsAsync<ArgumentException>(() => censo.GestionarPertenenciaAsync(educando.Id, false,
            OperacionPertenencia.DarDeBaja, alta.AddDays(-1), "Prueba"));
        await censo.GestionarPertenenciaAsync(educando.Id, false, OperacionPertenencia.DarDeBaja, baja, "Cambio de grupo");
        await censo.GestionarPertenenciaAsync(educando.Id, false, OperacionPertenencia.Reactivar, regreso);
        await censo.GestionarPertenenciaAsync(educando.Id, false, OperacionPertenencia.RegistrarAlta, regreso);

        var historial = await censo.ObtenerHistorialAsync(educando.Id, false);
        Assert.Equal(2, historial.Periodos.Count);
        var cerrado = Assert.Single(historial.Periodos, p => !p.Vigente);
        Assert.Equal(alta, cerrado.FechaAlta);
        Assert.Equal(baja, cerrado.FechaBaja);
        Assert.Equal("Cambio de grupo", cerrado.MotivoBaja);
        Assert.Equal(regreso, Assert.Single(historial.Periodos, p => p.Vigente).FechaAlta);
        Assert.Equal(3, historial.Eventos.Count);
        var evento = Assert.Single(historial.Eventos, e => e.Accion == "SocioBaja");
        Assert.Equal(baja, evento.FechaEfectiva);
        Assert.Equal("Secretaría de pruebas", evento.Actor);
        Assert.Null(evento.Detalles);
        Assert.True(educando.Activo);
        Assert.Null(educando.FechaBaja);

        var otro = new ServicioCensoSecretaria(db, tenant, new AlcanceFijo(AlcanceSeccion.Ninguno), new UsuarioActualFijo(null));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => otro.ObtenerHistorialAsync(educando.Id, false));
    }

    [Fact]
    public async Task BajaCensalDeAdultoNoCambiaElEstadoDeSuCuenta()
    {
        var tenant = Tenant(_org, "adultos");
        await using var db = new WebScoutDbContext(_base.Opciones, tenant);
        var adulto = new UsuarioScout { Id = _actor, OrganizacionId = _org, NombreCompleto = "Adulto sintético" };
        db.Users.Add(adulto);
        await db.SaveChangesAsync();
        var censo = new ServicioCensoSecretaria(db, tenant, AlcanceFijo.Global, new UsuarioActualFijo(_actor));
        await censo.GestionarPertenenciaAsync(adulto.Id, true, OperacionPertenencia.RegistrarAlta, new DateOnly(2024, 9, 1));
        await censo.GestionarPertenenciaAsync(adulto.Id, true, OperacionPertenencia.DarDeBaja, new DateOnly(2025, 6, 15), "Baja de prueba");
        var fila = Assert.Single(await censo.ListarAdultosAsync());
        Assert.True(fila.CuentaActiva);
        Assert.Null(fila.AltaEfectiva);
        Assert.Equal(new DateOnly(2025, 6, 15), Assert.Single((await censo.ObtenerHistorialAsync(adulto.Id, true)).Periodos).FechaBaja);
    }

    [Fact]
    public async Task LaInvitacionProtegidaActivaUnaCuentaParaDosHermanosYSeConsumeUnaVez()
    {
        await using var db = new WebScoutDbContext(_base.Opciones, Tenant(_org, "familias"));
        var primero = SembrarContacto(db, "Primer educando");
        var segundo = SembrarContacto(db, "Segundo educando");
        db.Users.Add(new UsuarioScout { Id = _actor, OrganizacionId = _org, NombreCompleto = "Secretaría de pruebas" });
        db.Roles.Add(new RolScout(RolesScout.Familia) { Id = Guid.NewGuid(), NormalizedName = "FAMILIA" });
        await db.SaveChangesAsync();

        var correo = new FakeServicioEmail();
        using var proveedor = CrearProveedor(db, Tenant(_org, "familias"), correo);
        using var scope = proveedor.CreateScope();
        var servicio = scope.ServiceProvider.GetRequiredService<ServicioInvitacionTutor>();
        var origen = new Uri("https://familias.scoutsclm.org/secretaria/censo");
        var datos = new DatosInvitacionTutor("Tutor sintético", "familia@example.org", null, VinculoTutela.TutorLegal, true, false);
        await servicio.InvitarAsync(primero, 1, datos, origen);
        await servicio.InvitarAsync(segundo, 1, datos with { AutorizaActividades = false }, origen);
        Assert.Single(await db.Users.ToListAsync());
        Assert.Empty(await db.TutelasEducandos.ToListAsync());
        var mensaje = Assert.Single(await db.MensajesOutbox.ToListAsync());
        Assert.DoesNotContain("activar-tutor#", mensaje.CuerpoHtml);
        Assert.DoesNotContain("activar-tutor#", mensaje.CuerpoTextoPlano);
        Assert.Single(await servicio.InvitacionesPendientesAsync(primero));
        Assert.Single(await servicio.InvitacionesPendientesAsync(segundo));

        var outbox = scope.ServiceProvider.GetRequiredService<IServicioOutbox>();
        Assert.Equal(1, await outbox.ProcesarLotePendienteAsync());
        var html = Assert.Single(correo.MensajesEnviados).Html;
        var codigo = System.Text.RegularExpressions.Regex.Match(html, "/activar-tutor#([A-Za-z0-9_-]{43})").Groups[1].Value;
        Assert.NotEmpty(codigo);
        Assert.Equal(ResultadoActivacionTutor.ContrasenaNoValida, await servicio.ActivarAsync(codigo, "corta"));
        var tenantAjeno = Tenant(Guid.NewGuid(), "otro");
        await using var dbAjeno = new WebScoutDbContext(_base.Opciones, tenantAjeno);
        using var proveedorAjeno = CrearProveedor(dbAjeno, tenantAjeno, correo);
        using var scopeAjeno = proveedorAjeno.CreateScope();
        Assert.Equal(ResultadoActivacionTutor.NoDisponible,
            await scopeAjeno.ServiceProvider.GetRequiredService<ServicioInvitacionTutor>().ActivarAsync(codigo, "Password-Prueba-2026"));

        Assert.Equal(ResultadoActivacionTutor.Correcta, await servicio.ActivarAsync(codigo, "Password-Prueba-2026"));
        var cuenta = await db.Users.SingleAsync(u => u.Email == "familia@example.org");
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<UsuarioScout>>();
        Assert.True(await manager.CheckPasswordAsync(cuenta, "Password-Prueba-2026"));
        Assert.True(await manager.IsInRoleAsync(cuenta, RolesScout.Familia));
        var tutelas = await db.TutelasEducandos.OrderBy(t => t.EducandoId).ToListAsync();
        Assert.Equal(2, tutelas.Count);
        Assert.All(tutelas, t => { Assert.Equal(cuenta.Id, t.TutorId); Assert.True(t.AccesoPortal); });
        Assert.True(tutelas.Single(t => t.EducandoId == primero).AutorizaActividades);
        Assert.False(tutelas.Single(t => t.EducandoId == segundo).AutorizaActividades);
        Assert.All(await db.ContactosTutorAsde.ToListAsync(), c => Assert.Equal(cuenta.Id, c.TutorVinculadoId));
        Assert.Equal(ResultadoActivacionTutor.NoDisponible, await servicio.ActivarAsync(codigo, "Password-Prueba-2026"));
    }

    [Fact]
    public async Task LaInvitacionCaducadaYElContactoVinculadoManualmenteImpidenActivar()
    {
        var tenant = Tenant(_org, "familias");
        await using var db = new WebScoutDbContext(_base.Opciones, tenant);
        var edu = SembrarContacto(db, "Educando de prueba");
        db.Users.Add(new UsuarioScout { Id = _actor, OrganizacionId = _org, NombreCompleto = "Cuenta existente" });
        db.Roles.Add(new RolScout(RolesScout.Familia) { Id = Guid.NewGuid(), NormalizedName = "FAMILIA" });
        await db.SaveChangesAsync();
        var correo = new FakeServicioEmail();
        using var proveedor = CrearProveedor(db, tenant, correo);
        using var scope = proveedor.CreateScope();
        var servicio = scope.ServiceProvider.GetRequiredService<ServicioInvitacionTutor>();
        var datos = new DatosInvitacionTutor("Tutor sintético", "familia@example.org", null, VinculoTutela.TutorLegal, false, false);
        await servicio.InvitarAsync(edu, 1, datos, new Uri("https://familias.scoutsclm.org/secretaria/censo"));
        var outbox = scope.ServiceProvider.GetRequiredService<IServicioOutbox>();
        await outbox.ProcesarLotePendienteAsync();
        var codigo = System.Text.RegularExpressions.Regex.Match(Assert.Single(correo.MensajesEnviados).Html,
            "/activar-tutor#([A-Za-z0-9_-]{43})").Groups[1].Value;
        var invitacion = await db.InvitacionesTutor.SingleAsync();
        invitacion.CaducaUtc = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
        Assert.Equal(ResultadoActivacionTutor.NoDisponible, await servicio.ActivarAsync(codigo, "Password-Prueba-2026"));

        invitacion.CaducaUtc = DateTime.UtcNow.AddMinutes(5);
        await db.SaveChangesAsync();
        var censo = new ServicioCensoSecretaria(db, tenant, AlcanceFijo.Global, new UsuarioActualFijo(_actor));
        await censo.GuardarTutelaAsync(edu, _actor, VinculoTutela.TutorLegal, true, false, false, 1);
        Assert.Equal(ResultadoActivacionTutor.NoDisponible, await servicio.ActivarAsync(codigo, "Password-Prueba-2026"));
        Assert.Single(await db.Users.ToListAsync());
    }

    private Guid SembrarContacto(WebScoutDbContext db, string nombre)
    {
        var educando = new Educando { OrganizacionId = _org, Nombre = nombre, Apellidos = "Sintético",
            FechaNacimiento = new DateOnly(2015, 1, 1) };
        db.Educandos.Add(educando);
        db.ContactosTutorAsde.Add(new ContactoTutorAsde { OrganizacionId = _org, EducandoId = educando.Id, Posicion = 1,
            Nombre = "Tutor sintético", Correo = "familia@example.org" });
        return educando.Id;
    }

    private ServiceProvider CrearProveedor(WebScoutDbContext db, ITenantContext tenant, FakeServicioEmail correo)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(db);
        services.AddScoutIdentity();
        services.AddSingleton<ITenantContext>(tenant);
        services.AddSingleton<IHostEnvironment>(new EntornoPruebas());
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
        services.AddSingleton<ProtectorAvisoActivacion>();
        services.AddSingleton<IUsuarioActual>(new UsuarioActualFijo(_actor));
        services.AddSingleton<IServicioAlcanceSeccion>(AlcanceFijo.Global);
        services.AddSingleton<IServicioOutbox>(sp => new ServicioOutbox(db, correo,
            NullLogger<ServicioOutbox>.Instance, sp.GetRequiredService<ProtectorAvisoActivacion>()));
        services.AddScoped<ServicioInvitacionTutor>();
        return services.BuildServiceProvider();
    }

    private static TenantContext Tenant(Guid org, string slug)
    {
        var tenant = new TenantContext();
        tenant.SetTenant(org, slug, "Grupo sintético", 1);
        return tenant;
    }

    private sealed class EntornoPruebas : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "WebScout";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    public void Dispose() => _base.Dispose();
}
