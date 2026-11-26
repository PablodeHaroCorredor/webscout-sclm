using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using WebScout.Web.Common.Domain;
using WebScout.Web.Features.Audit.Services;
using WebScout.Web.Features.Identity.Domain;
using WebScout.Web.Features.Identity.Services;
using WebScout.Web.Features.Orders.Domain;
using WebScout.Web.Features.Orders.Services;
using WebScout.Web.Features.Participants.Domain;
using WebScout.Web.Infrastructure.Persistence;
using WebScout.Web.Infrastructure.Tenancy;
using Xunit;

namespace WebScout.IntegrationTests;

/// <summary>
/// Issue #71: los pedidos de material respetan el alcance por sección en servidor.
/// El Coordinador de sección gestiona solo los pedidos de educandos de su sección; los pedidos sin sección
/// («para la familia») quedan para el alcance global y un Scouter sin coordinación no gestiona pedidos.
/// </summary>
public class PedidosAlcanceSeccionTests : IDisposable
{
    private static readonly Guid Org = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly AlcanceFijo CoordinadorManada = new(AlcanceSeccion.DeSeccion(RamaScout.Manada, FuncionSeccion.Coordinador));
    private static readonly AlcanceFijo ScouterManada = new(AlcanceSeccion.DeSeccion(RamaScout.Manada, FuncionSeccion.Scouter));

    private readonly BaseDatosPostgresPruebas _baseDatos = BaseDatosPostgresPruebas.Crear();
    private readonly Guid _familiaId = Guid.NewGuid();
    private readonly Guid _productoId;
    private readonly Guid _pedidoManada;
    private readonly Guid _pedidoTropa;
    private readonly Guid _pedidoFamilia;

    public PedidosAlcanceSeccionTests()
    {
        using var db = new WebScoutDbContext(_baseDatos.Opciones, Tenant());
        db.GruposScout.Add(new GrupoScout
        {
            Id = Org,
            Nombre = "Grupo Scout Lestonnac 330",
            Slug = "lestonnac",
            NumeroGrupo = 330,
            EmailContacto = "coordinacion@example.org",
            Activo = true,
            Paleta = PaletteConfig.DefaultLestonnac
        });
        db.Users.Add(new UsuarioScout
        {
            Id = _familiaId,
            OrganizacionId = Org,
            NombreCompleto = "Familia sintética",
            UserName = "familia@example.org",
            NormalizedUserName = "FAMILIA@EXAMPLE.ORG",
            Email = "familia@example.org",
            NormalizedEmail = "FAMILIA@EXAMPLE.ORG"
        });
        var lobato = NuevoEducando("Lobato", RamaScout.Manada);
        var scout = NuevoEducando("Scout", RamaScout.Tropa);
        db.Educandos.AddRange(lobato, scout);
        db.TutelasEducandos.AddRange(TutelaEducando.Inicial(lobato), TutelaEducando.Inicial(scout));
        db.SaveChanges();

        // Los pedidos los crea la familia (alcance global en el servicio: crear no depende del alcance del Kraal)
        var servicio = Servicio(db, AlcanceFijo.Global);
        _productoId = servicio.ObtenerCatalogoAsync(Org).GetAwaiter().GetResult().First().Id;
        _pedidoManada = Crear(servicio, lobato.Id).Id;
        _pedidoTropa = Crear(servicio, scout.Id).Id;
        _pedidoFamilia = Crear(servicio, null).Id;
    }

    public void Dispose() => _baseDatos.Dispose();

    [Fact]
    public async Task CrearPedido_GuardaLaSeccionDelEducando_YNulaSiEsParaLaFamilia()
    {
        using var db = new WebScoutDbContext(_baseDatos.Opciones, Tenant());
        var ramas = await db.PedidosMaterial.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p.Rama);

        Assert.Equal(RamaScout.Manada, ramas[_pedidoManada]);
        Assert.Equal(RamaScout.Tropa, ramas[_pedidoTropa]);
        Assert.Null(ramas[_pedidoFamilia]);
    }

    [Fact]
    public async Task CrearPedido_RequiereAccesoAlPortalEnLaTutela()
    {
        using var db = new WebScoutDbContext(_baseDatos.Opciones, Tenant());
        var educandoId = await db.PedidosMaterial.Where(p => p.Id == _pedidoManada).Select(p => p.EducandoId).SingleAsync();
        var tutela = await db.TutelasEducandos.SingleAsync(t => t.EducandoId == educandoId && t.TutorId == _familiaId);
        tutela.AccesoPortal = false;
        tutela.AutorizaActividades = false;
        await db.SaveChangesAsync();

        var servicio = Servicio(db, AlcanceFijo.Global);
        await Assert.ThrowsAsync<InvalidOperationException>(() => servicio.CrearPedidoAsync(Org, _familiaId,
            new CrearPedidoDto(educandoId, null, [new CrearLineaPedidoDto(_productoId, null, 1)]), "familia@example.org"));
        Assert.Equal(3, await db.PedidosMaterial.CountAsync());
    }

    [Fact]
    public async Task Coordinador_VeSoloLosPedidosDeSuSeccion()
    {
        using var db = new WebScoutDbContext(_baseDatos.Opciones, Tenant());
        var servicio = Servicio(db, CoordinadorManada);

        var pedidos = await servicio.ObtenerPedidosKraalAsync(Org);
        var resumen = await servicio.ObtenerResumenKraalAsync(Org);

        Assert.Equal([_pedidoManada], pedidos.Select(p => p.Id));
        Assert.Equal(1, resumen.TotalPedidos);
    }

    [Fact]
    public async Task AlcanceGlobal_VeTodos_IncluidosLosPedidosSinSeccion()
    {
        using var db = new WebScoutDbContext(_baseDatos.Opciones, Tenant());
        var pedidos = await Servicio(db, AlcanceFijo.Global).ObtenerPedidosKraalAsync(Org);

        Assert.Equal(3, pedidos.Count);
        Assert.Contains(pedidos, p => p.Id == _pedidoFamilia);
    }

    [Fact]
    public async Task ScouterSinCoordinacion_NoVeNiGestionaPedidos()
    {
        using var db = new WebScoutDbContext(_baseDatos.Opciones, Tenant());
        var servicio = Servicio(db, ScouterManada);

        Assert.Empty(await servicio.ObtenerPedidosKraalAsync(Org));
        Assert.Equal(0, (await servicio.ObtenerResumenKraalAsync(Org)).TotalPedidos);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.CambiarEstadoPedidoAsync(_pedidoManada, EstadoPedidoMaterial.Revisado, null, "scouter"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Coordinador_NoCambiaElEstadoDePedidosAjenos(bool deOtraSeccion)
    {
        var pedidoId = deOtraSeccion ? _pedidoTropa : _pedidoFamilia;
        using (var db = new WebScoutDbContext(_baseDatos.Opciones, Tenant()))
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                Servicio(db, CoordinadorManada).CambiarEstadoPedidoAsync(pedidoId, EstadoPedidoMaterial.Entregado, null, "coordinador"));
        }

        using var lectura = new WebScoutDbContext(_baseDatos.Opciones, Tenant());
        Assert.Equal(EstadoPedidoMaterial.Solicitado, (await lectura.PedidosMaterial.SingleAsync(p => p.Id == pedidoId)).Estado);
    }

    [Fact]
    public async Task Coordinador_CambiaElEstadoDeUnPedidoDeSuSeccion()
    {
        using var db = new WebScoutDbContext(_baseDatos.Opciones, Tenant());
        await Servicio(db, CoordinadorManada).CambiarEstadoPedidoAsync(_pedidoManada, EstadoPedidoMaterial.Revisado, null, "coordinador");

        Assert.Equal(EstadoPedidoMaterial.Revisado, (await db.PedidosMaterial.AsNoTracking().SingleAsync(p => p.Id == _pedidoManada)).Estado);
    }

    [Fact]
    public async Task CsvDeAprovisionamiento_SoloIncluyeElAlcance_AunquePidaOtrosPedidos()
    {
        using var db = new WebScoutDbContext(_baseDatos.Opciones, Tenant());
        var servicio = Servicio(db, CoordinadorManada);

        var (porDefecto, _) = await servicio.GenerarCsvAprovisionamientoAsync(Org);
        var (pidiendoAjenos, _) = await servicio.GenerarCsvAprovisionamientoAsync(Org, [_pedidoTropa, _pedidoFamilia]);

        var csv = Encoding.UTF8.GetString(porDefecto);
        Assert.Contains("Lobato", csv);
        Assert.DoesNotContain("Scout Sintético", csv);
        Assert.Contains("Total Pedidos Seleccionados:;1", csv);
        Assert.Contains("Total Pedidos Seleccionados:;0", Encoding.UTF8.GetString(pidiendoAjenos));
    }

    [Fact]
    public async Task CancelarPedido_SoloElSolicitante()
    {
        using var db = new WebScoutDbContext(_baseDatos.Opciones, Tenant());
        var servicio = Servicio(db, AlcanceFijo.Global);

        // Otra cuenta existente del grupo no puede cancelar un pedido ajeno
        var otraCuenta = Guid.NewGuid();
        db.Users.Add(new UsuarioScout
        {
            Id = otraCuenta,
            OrganizacionId = Org,
            NombreCompleto = "Otra familia sintética",
            UserName = "otra@example.org",
            NormalizedUserName = "OTRA@EXAMPLE.ORG",
            Email = "otra@example.org",
            NormalizedEmail = "OTRA@EXAMPLE.ORG"
        });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            servicio.CancelarPedidoFamiliaAsync(_pedidoManada, otraCuenta, "No es mío", "otra@example.org"));

        await servicio.CancelarPedidoFamiliaAsync(_pedidoManada, _familiaId, "Ya no lo necesitamos", "familia@example.org");
        Assert.Equal(EstadoPedidoMaterial.Cancelado, (await db.PedidosMaterial.AsNoTracking().SingleAsync(p => p.Id == _pedidoManada)).Estado);
    }

    // ---- Utilidades ----

    private static TenantContext Tenant()
    {
        var tenant = new TenantContext();
        tenant.SetTenant(Org, "lestonnac", "Grupo Scout Lestonnac 330", 330);
        return tenant;
    }

    private static ServicioPedidosMaterial Servicio(WebScoutDbContext db, IServicioAlcanceSeccion alcance)
    {
        var auditoria = new ServicioAuditoria(db, Tenant(), new HttpContextAccessor(), NullLogger<ServicioAuditoria>.Instance);
        return new ServicioPedidosMaterial(db, auditoria, NullLogger<ServicioPedidosMaterial>.Instance, alcance);
    }

    private Educando NuevoEducando(string nombre, RamaScout rama) => new()
    {
        Id = Guid.NewGuid(),
        OrganizacionId = Org,
        TutorLegalId = _familiaId,
        Nombre = nombre,
        Apellidos = "Sintético",
        RamaActual = rama,
        FechaNacimiento = new DateOnly(2015, 6, 1),
        Activo = true
    };

    private PedidoMaterial Crear(ServicioPedidosMaterial servicio, Guid? educandoId) =>
        servicio.CrearPedidoAsync(Org, _familiaId,
            new CrearPedidoDto(educandoId, null, [new CrearLineaPedidoDto(_productoId, null, 1)]),
            "familia@example.org").GetAwaiter().GetResult();
}
