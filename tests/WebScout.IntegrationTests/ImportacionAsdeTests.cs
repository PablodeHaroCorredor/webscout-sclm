using System.Text;
using Microsoft.EntityFrameworkCore;
using WebScout.Web.Features.Identity.Domain;
using WebScout.Web.Features.Participants.Censo;
using WebScout.Web.Features.Participants.Domain;
using WebScout.Web.Features.Participants.ImportarAsde;
using WebScout.Web.Features.Participants.Services;
using WebScout.Web.Infrastructure.Persistence;
using WebScout.Web.Infrastructure.Tenancy;
using Xunit;

namespace WebScout.IntegrationTests;

public sealed class ImportacionAsdeTests : IDisposable
{
    private readonly BaseDatosPostgresPruebas _base = BaseDatosPostgresPruebas.Crear();
    private readonly Guid _organizacion = Guid.NewGuid();

    [Fact]
    public async Task CruzaLosDosCsv_ImportaAdultoYEducandoSinCrearAccesos_YEsIdempotente()
    {
        var (db, tenant, actor) = await CrearCensoAsync(_organizacion);
        await using var contexto = db;
        var servicio = CrearServicio(db, tenant, actor);
        var educandoId = Guid.NewGuid();
        var adultoId = Guid.NewGuid();
        var historico = Guid.NewGuid();
        var m = Csv(Membresias, [Membresia(educandoId, "lobatos"), Membresia(adultoId, "scouters")], bom: true);
        var p = Csv(Personas, [
            Persona(educandoId, "91001", nombre: "Educando, sintético", tutor: "Tutoría de prueba", correo: "tutor@example.org"),
            Persona(adultoId, "91002", nombre: "Voluntario sintético", nacimiento: ""),
            Persona(historico, "91003", nombre: "Ficha histórica sintética")
        ]);

        var vista = await servicio.PrevisualizarAsync(m, p);
        Assert.Empty(vista.Incidencias);
        Assert.Equal(1, vista.PersonasSinMembresia);
        Assert.All(vista.Filas, f => Assert.Equal(EstadoFilaAsde.Alta, f.Estado));
        Assert.Contains(vista.Filas, f => f.Seccion == "Manada" && f.NumeroSocio == "91001");
        Assert.Empty(await db.Educandos.ToListAsync());

        Assert.Equal(new ResultadoImportacionAsde(2, 0), await servicio.AplicarAsync(vista, [educandoId, adultoId]));
        var educando = await db.Educandos.SingleAsync();
        Assert.Equal("Educando, sintético", educando.Nombre);
        Assert.Null(educando.TutorLegalId);
        Assert.Empty(await db.TutelasEducandos.ToListAsync());
        Assert.Empty(await db.FichasMedicas.ToListAsync());
        Assert.Empty(await db.UserRoles.ToListAsync());
        Assert.Empty(await db.MensajesOutbox.ToListAsync());
        var censo = new ServicioCensoSecretaria(db, tenant, AlcanceFijo.Global, new UsuarioActualFijo(actor));
        Assert.Contains(await censo.ListarAdultosAsync(), a => a.NumeroSocio == "91002" && !a.CuentaActiva);
        Assert.Equal(new DateOnly(2024, 9, 17), Assert.Single(await censo.ListarEducandosAsync(true)).AltaAsde);
        Assert.Equal(RamaScout.Manada, Assert.Single(await db.InscripcionesRonda.ToListAsync()).Rama);
        Assert.Equal("tutor@example.org", Assert.Single((await censo.ObtenerDetalleAsync(educando.Id)).ContactosAsde).Correo);
        var auditoria = await db.RegistrosAuditoria.SingleAsync(a => a.Accion == "ImportacionCensoAsde");
        Assert.Contains(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(m)), auditoria.Detalles);
        Assert.DoesNotContain("Tutoría", auditoria.Detalles);
        Assert.DoesNotContain("PRUEBA-COLUMNA-EXCLUIDA", auditoria.Detalles);
        Assert.Equal(actor, auditoria.UsuarioId);
        Assert.All((await servicio.PrevisualizarAsync(m, p)).Filas, f => Assert.Equal(EstadoFilaAsde.SinCambios, f.Estado));
    }

    [Fact]
    public async Task Reimportar_CompletaDniSinMostrarloNiSobrescribirUnDocumentoRegistrado()
    {
        const string documentoAsde = "00000000Z";
        const string documentoManual = "00000001R";
        var (db, tenant, actor) = await CrearCensoAsync(_organizacion);
        await using var contexto = db;
        var servicio = CrearServicio(db, tenant, actor);
        var id = Guid.NewGuid();
        var membresias = Csv(Membresias, [Membresia(id, "lobatos")]);
        var sinDocumento = Csv(Personas, [Persona(id, "91001")]);
        var conDocumento = Csv([.. Personas, "Número de documento de identidad", "Tipo de documento de identidad"],
            [[.. Persona(id, "91001"), "00.000.000-z", "DNI"]]);

        await servicio.AplicarAsync(await servicio.PrevisualizarAsync(membresias, sinDocumento), [id]);
        var previa = await servicio.PrevisualizarAsync(membresias, conDocumento);
        var cambio = Assert.Single(Assert.Single(previa.Filas).Cambios);
        Assert.Equal(new CambioAsde("DNI / NIE", "Sin registrar", "Registrar documento"), cambio);
        Assert.Equal(new ResultadoImportacionAsde(0, 1), await servicio.AplicarAsync(previa, [id]));
        var educando = await db.Educandos.SingleAsync();
        Assert.Equal(documentoAsde, educando.Dni);
        Assert.Equal(EstadoFilaAsde.SinCambios, Assert.Single((await servicio.PrevisualizarAsync(membresias, conDocumento)).Filas).Estado);
        Assert.All(await db.RegistrosAuditoria.ToListAsync(), evento => Assert.DoesNotContain(documentoAsde, evento.Detalles ?? ""));

        educando.Dni = documentoManual;
        await db.SaveChangesAsync();
        var origenActualizado = Csv([.. Personas, "Número de documento de identidad", "Tipo de documento de identidad"],
            [[.. Persona(id, "91001", nombre: "Nombre corregido de prueba"), documentoAsde, "DNI"]]);
        var conflicto = await servicio.PrevisualizarAsync(membresias, origenActualizado);
        Assert.Contains(conflicto.Incidencias, i => i.Motivo.Contains("Se conserva el de WebScout"));
        await servicio.AplicarAsync(conflicto, [id]);
        Assert.Equal(documentoManual, (await db.Educandos.SingleAsync()).Dni);
    }

    [Fact]
    public async Task Windows1252_DetectaConflictos_YSoloAplicaLaSeleccionValida()
    {
        var (db, tenant, actor) = await CrearCensoAsync(_organizacion);
        await using var contexto = db;
        var servicio = CrearServicio(db, tenant, actor);
        var valido = Guid.NewGuid();
        var omitido = Guid.NewGuid();
        var invalido = Guid.NewGuid();
        var duplicado = Guid.NewGuid();
        var huerfano = Guid.NewGuid();
        var inactivo = Guid.NewGuid();

        var m = Csv(Membresias, [
            Membresia(valido, "escultas"), Membresia(omitido, "rovers"), Membresia(invalido, "scouts", fecha: "99/01/2024"),
            Membresia(duplicado, "scouts"), Membresia(duplicado, "castores"), Membresia(huerfano, "scouts"),
            Membresia(inactivo, "scouts", activa: false)
        ], windows1252: true);
        var p = Csv(Personas, [
            Persona(valido, "92001", nombre: "Íñigo sintético"), Persona(omitido, "92002"), Persona(invalido, "92003"),
            Persona(duplicado, "92004"), Persona(inactivo, "92005")
        ], windows1252: true);

        var vista = await servicio.PrevisualizarAsync(m, p);
        Assert.Equal(4, vista.Incidencias.Count);
        Assert.Contains(vista.Incidencias, i => i.Archivo == "Membresías" && i.Fila == 5 && i.Motivo.Contains("fecha de alta"));
        Assert.Equal(1, vista.MembresiasInactivas);
        Assert.Equal(2, vista.Filas.Count);
        await Assert.ThrowsAsync<ArgumentException>(() => servicio.AplicarAsync(vista, [invalido, valido]));
        Assert.Empty(await db.Educandos.ToListAsync());
        Assert.Equal(new ResultadoImportacionAsde(1, 0), await servicio.AplicarAsync(vista, [valido]));
        Assert.Equal("Íñigo sintético", (await db.Educandos.SingleAsync()).Nombre);
    }

    [Fact]
    public async Task VinculaPorNumeroConservaTutela_YUnaAusenciaNoCausaBaja()
    {
        var (db, tenant, actor) = await CrearCensoAsync(_organizacion);
        await using var contexto = db;
        var educando = new Educando
        {
            OrganizacionId = _organizacion, TutorLegalId = actor, Nombre = "Nombre anterior", Apellidos = "Sintético",
            FechaNacimiento = new DateOnly(2014, 5, 2), RamaActual = RamaScout.Manada
        };
        db.Educandos.Add(educando);
        (await db.Users.SingleAsync(u => u.Id == actor)).Email = "vinculado@example.org";
        db.NumerosSocioAsde.Add(new NumeroSocioAsde { OrganizacionId = _organizacion, Numero = "93001", EducandoId = educando.Id });
        await db.SaveChangesAsync();
        var servicio = CrearServicio(db, tenant, actor);
        var persona = Guid.NewGuid();
        var vista = await servicio.PrevisualizarAsync(Csv(Membresias, [Membresia(persona, "scouts")]),
            Csv(Personas, [Persona(persona, "93001", nombre: "Nombre actualizado", correo: "declarado@example.org")]));
        var cambio = Assert.Single(vista.Filas);
        Assert.Equal(EstadoFilaAsde.Cambio, cambio.Estado);
        Assert.Contains("correo diferente", cambio.Observacion);
        Assert.Contains(cambio.Cambios, c => c.Campo == "Rama" && c.Actual == "Manada" && c.Propuesto == "Tropa");
        await servicio.AplicarAsync(vista, [persona]);
        Assert.Equal(educando.Id, (await db.Educandos.SingleAsync()).Id);
        Assert.Equal(actor, (await db.TutelasEducandos.SingleAsync()).TutorId);
        Assert.Equal("vinculado@example.org", (await db.Users.SingleAsync(u => u.Id == actor)).Email);

        var otro = Guid.NewGuid();
        var ausencia = await servicio.PrevisualizarAsync(Csv(Membresias, [Membresia(otro, "rovers")]),
            Csv(Personas, [Persona(otro, "93002", nombre: "Otro educando sintético")]));
        Assert.Single(ausencia.Ausencias);
        await servicio.AplicarAsync(ausencia, [otro]);
        Assert.True(await db.Educandos.AnyAsync(e => e.Id == educando.Id && e.Activo));
    }

    [Fact]
    public async Task LaVistaNoPuedeAplicarseEnOtroGrupoNiConUnaCuentaSinPermiso()
    {
        var (db, tenant, actor) = await CrearCensoAsync(_organizacion);
        await using var contexto = db;
        var (ajeno, otroTenant, otroActor) = await CrearCensoAsync(Guid.NewGuid());
        await using var otroContexto = ajeno;
        var servicio = CrearServicio(db, tenant, actor);
        var persona = Guid.NewGuid();
        var m = Csv(Membresias, [Membresia(persona, "castores")]);
        var p = Csv(Personas, [Persona(persona, "94001")]);
        var vista = await servicio.PrevisualizarAsync(m, p);

        var sinPermiso = new ServicioImportacionAsde(db, tenant, new AlcanceFijo(WebScout.Web.Features.Identity.Services.AlcanceSeccion.Ninguno),
            new UsuarioActualFijo(actor));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => sinPermiso.PrevisualizarAsync(m, p));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => sinPermiso.AplicarAsync(vista, [persona]));
        var otroServicio = CrearServicio(ajeno, otroTenant, otroActor);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => otroServicio.AplicarAsync(vista, [persona]));
        var vistaAjena = await otroServicio.PrevisualizarAsync(m, p);
        await otroServicio.AplicarAsync(vistaAjena, [persona]);
        await servicio.AplicarAsync(vista, [persona]);
        Assert.Single(await db.RegistrosAsde.ToListAsync());
        Assert.Single(await ajeno.RegistrosAsde.ToListAsync());
    }

    [Fact]
    public async Task UnaVistaObsoletaNoSobrescribeUnaFichaYLosTutoresPuedenCompletarLaFichaMedicaDespues()
    {
        var (db, tenant, actor) = await CrearCensoAsync(_organizacion);
        await using var contexto = db;
        var servicio = CrearServicio(db, tenant, actor);
        var persona = Guid.NewGuid();
        var membresia = Membresia(persona, "castores");
        var m = Csv(Membresias, [membresia]);
        var p = Csv(Personas, [Persona(persona, "95001")]);
        var alta = await servicio.PrevisualizarAsync(m, p);
        await servicio.AplicarAsync(alta, [persona]);
        var vistaObsoleta = await servicio.PrevisualizarAsync(m, Csv(Personas, [Persona(persona, "95001", nombre: "Cambio en ASDE")]));
        var educando = await db.Educandos.SingleAsync();
        educando.Nombre = "Edición local";
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => servicio.AplicarAsync(vistaObsoleta, [persona]));
        Assert.Equal("Edición local", (await db.Educandos.AsNoTracking().SingleAsync()).Nombre);

        db.Roles.Add(new RolScout(RolesScout.Familia) { Id = Guid.NewGuid(), NormalizedName = "FAMILIA" });
        await db.SaveChangesAsync();
        var identidad = new UsuarioActualFijo(actor);
        var censo = new ServicioCensoSecretaria(db, tenant, AlcanceFijo.Global, identidad);
        await censo.GuardarTutelaAsync(educando.Id, actor, VinculoTutela.TutorLegal, true, true, true);
        Assert.Equal(actor, (await db.Educandos.SingleAsync()).TutorLegalId);
        var familias = new ServicioEducandos(db, AlcanceFijo.Global, identidad);
        await familias.ActualizarFichaMedicaAsync(new FichaMedica
        {
            EducandoId = educando.Id, NumeroSeguridadSocial = "PRUEBA", TelefonoEmergenciaPrincipal = "000000000"
        });
        Assert.Equal(educando.Id, (await db.FichasMedicas.SingleAsync()).EducandoId);
    }

    private async Task<(WebScoutDbContext Db, TenantContext Tenant, Guid Actor)> CrearCensoAsync(Guid org)
    {
        var tenant = new TenantContext();
        tenant.SetTenant(org, "asde-prueba", "Grupo sintético", 1);
        var db = new WebScoutDbContext(_base.Opciones, tenant);
        var actor = Guid.NewGuid();
        db.Users.Add(new UsuarioScout { Id = actor, OrganizacionId = org, NombreCompleto = "Secretaría de pruebas" });
        await db.SaveChangesAsync();
        return (db, tenant, actor);
    }

    private static ServicioImportacionAsde CrearServicio(WebScoutDbContext db, TenantContext tenant, Guid actor) =>
        new(db, tenant, AlcanceFijo.Global, new UsuarioActualFijo(actor));

    private static readonly string[] Membresias =
    [
        "ID", "stic_contacts_relationships_contactscontacts_ida", "Activo", "Estado", "Sección", "Fecha de alta",
        "Fecha de baja", "Eliminado", "Nº de socio/a Scout España", "Creado por", "Creado por"
    ];
    private static readonly string[] Personas =
    [
        "ID", "Nombre", "Apellidos", "Fecha de nacimiento", "Nº de socio Scouts de España", "Tutor 1. Nombre",
        "Tutor 1. Correo electrónico", "Tutor 1.  Móvil", "Tutor 2. Nombre", "Observaciones de alergia", "Contraseña área privada"
    ];

    private static string[] Membresia(Guid persona, string seccion, bool activa = true, string fecha = "17/09/2024") =>
        [Guid.NewGuid().ToString(), persona.ToString(), activa ? "1" : "0", activa ? "Activo" : "Baja", seccion, fecha, "", "0", "", "", ""];

    private static string[] Persona(Guid id, string numero, string nombre = "Educando de prueba",
        string nacimiento = "02/05/2014", string tutor = "", string correo = "") =>
        [id.ToString(), nombre, "Sintético", nacimiento, numero, tutor, correo, "", "", "PRUEBA-COLUMNA-EXCLUIDA", "PRUEBA-COLUMNA-EXCLUIDA"];

    private static byte[] Csv(string[] campos, string[][] filas, bool windows1252 = false, bool bom = false)
    {
        var separador = windows1252 ? ';' : ',';
        var texto = (bom ? "\uFEFF" : "") + (windows1252 ? "sep=;\r\n" : "") + Linea(campos) + "\r\n" +
            string.Join("\r\n", filas.Select(Linea));
        return windows1252 ? CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetBytes(texto) : Encoding.UTF8.GetBytes(texto);

        string Linea(string[] valores) => string.Join(separador, valores.Select(v => "\"" + v.Replace("\"", "\"\"") + "\""));
    }

    public void Dispose() => _base.Dispose();
}
