using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebScout.Web.Features.Audit.Domain;
using WebScout.Web.Features.Identity.Domain;
using WebScout.Web.Features.Identity.Services;
using WebScout.Web.Features.Participants.Domain;
using WebScout.Web.Infrastructure.Persistence;
using WebScout.Web.Infrastructure.Tenancy;

namespace WebScout.Web.Features.Participants.ImportarAsde;

public sealed class ServicioImportacionAsde(
    WebScoutDbContext db, ITenantContext tenant, IServicioAlcanceSeccion permisos, IUsuarioActual usuarioActual)
{
    public const long LimitePorArchivo = LectorAsde.MaxBytes;

    public async Task<VistaImportacionAsde> PrevisualizarAsync(byte[] membresias, byte[] personas)
    {
        var actor = await ExigirPermisoAsync();
        var lote = LectorAsde.Leer(membresias, personas);
        var ronda = await db.ObtenerRondaActivaAsync(tenant.CurrentTenantId);
        return await PrepararAsync(lote, actor, ronda);
    }

    public async Task<ResultadoImportacionAsde> AplicarAsync(VistaImportacionAsde vista, IReadOnlyCollection<Guid> seleccion)
    {
        var actor = await ExigirPermisoAsync();
        var organizacion = tenant.CurrentTenantId;
        if (vista.OrganizacionId != organizacion || vista.UsuarioId != actor)
        {
            throw new KeyNotFoundException("Esta importación no está disponible.");
        }

        var ids = seleccion.ToHashSet();
        var aprobadas = vista.Filas.Where(f => f.Estado is EstadoFilaAsde.Alta or EstadoFilaAsde.Cambio)
            .Where(f => ids.Contains(f.PersonaId)).ToArray();
        if (aprobadas.Length != ids.Count || ids.Count == 0)
        {
            throw new ArgumentException("Seleccione al menos un alta o cambio válido.");
        }

        await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var ronda = await db.ObtenerRondaActivaAsync(organizacion);
            var vigente = await PrepararAsync(vista.Lote, actor, ronda);
            var filasVigentes = vigente.Filas.ToDictionary(f => f.PersonaId);
            if (ronda != vista.RondaActiva || aprobadas.Any(f => !CoincideConVista(f, filasVigentes[f.PersonaId]) ||
                vista.Destinos[f.PersonaId] != vigente.Destinos[f.PersonaId]))
            {
                throw new InvalidOperationException("El censo o la ronda cambió desde la vista previa. Vuelva a analizar los CSV.");
            }

            var seleccionadas = vista.Lote.Filas.Where(f => ids.Contains(f.PersonaId)).ToArray();
            var loteId = Guid.NewGuid();
            foreach (var fila in seleccionadas)
            {
                await AplicarFilaAsync(fila, vigente.Destinos[fila.PersonaId], organizacion, ronda, actor, loteId,
                    filasVigentes[fila.PersonaId]);
            }

            var altas = aprobadas.Count(f => f.Estado == EstadoFilaAsde.Alta);
            var cambios = aprobadas.Length - altas;
            db.RegistrosAuditoria.Add(new RegistroAuditoria
            {
                Id = loteId, OrganizacionId = organizacion, UsuarioId = actor, Accion = "ImportacionCensoAsde", Origen = OrigenPertenencia.Asde,
                TipoRecurso = "Censo", Detalles = $"Membresías SHA-256 {vista.Lote.HuellaMembresias}\n" +
                    $"Personas SHA-256 {vista.Lote.HuellaPersonas}\nAltas {altas}. Cambios {cambios}. " +
                    $"Incidencias {vista.Incidencias.Count}. Ausencias para revisar {vista.Ausencias.Count}."
            });
            await db.SaveChangesAsync();
            await transaccion.CommitAsync();
            db.ChangeTracker.Clear();
            return new(altas, cambios);
        }
        catch (Exception ex) when (EsConflictoDeEscritura(ex))
        {
            db.ChangeTracker.Clear();
            throw new InvalidOperationException("El censo cambió mientras se aplicaba la importación. Vuelva a analizar los CSV.", ex);
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private static bool CoincideConVista(VistaFilaAsde anterior, VistaFilaAsde actual) =>
        anterior.Estado == actual.Estado && anterior.Observacion == actual.Observacion &&
        anterior.Cambios.SequenceEqual(actual.Cambios);

    private static bool EsConflictoDeEscritura(Exception ex) =>
        (ex is DbUpdateException ? ex.InnerException : ex) is PostgresException postgres &&
        postgres.SqlState is PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.DeadlockDetected;

    private async Task<VistaImportacionAsde> PrepararAsync(LoteAsde lote, Guid actor, string ronda)
    {
        var org = tenant.CurrentTenantId;
        var origenes = await db.RegistrosAsde.AsNoTracking().Where(a => a.OrganizacionId == org).ToListAsync();
        var porPersona = origenes.ToDictionary(a => a.PersonaId);
        var porTitular = origenes.ToDictionary(a => a.EducandoId ?? a.AdultoId!.Value);
        var porMembresia = origenes.ToDictionary(a => a.MembresiaId);
        var numeros = await db.NumerosSocioAsde.AsNoTracking().Where(n => n.OrganizacionId == org).ToListAsync();
        var porNumero = numeros.ToDictionary(n => n.Numero, StringComparer.OrdinalIgnoreCase);
        var numeroTitular = numeros.ToDictionary(n => n.EducandoId ?? n.AdultoId!.Value, n => n.Numero);

        var personas = await db.Educandos.AsNoTracking().Where(e => e.OrganizacionId == org)
            .Select(e => new PersonaCenso(e.Id, e.Nombre, e.Apellidos, e.FechaNacimiento, e.RamaActual, e.Activo, e.Dni)).ToListAsync();
        personas.AddRange(await db.Users.AsNoTracking().Where(u => u.OrganizacionId == org)
            .Select(u => new PersonaCenso(u.Id, u.NombreCompleto, null, null, null, u.Activo, null)).ToListAsync());
        var porId = personas.ToDictionary(p => p.Id);
        var porNombre = personas.ToLookup(p => LectorAsde.Normalizar(p.NombreCompleto));
        var tutores = (await db.ContactosTutorAsde.AsNoTracking().Where(c => c.OrganizacionId == org).ToListAsync())
            .ToDictionary(c => (c.EducandoId, c.Posicion));
        var correosVinculados = (await db.TutelasEducandos.AsNoTracking()
            .Where(t => t.OrganizacionId == org)
            .Join(db.Users.AsNoTracking().Where(u => u.OrganizacionId == org && u.Email != null),
                t => t.TutorId, u => u.Id, (t, u) => new { t.EducandoId, u.Email })
            .ToListAsync()).ToLookup(t => t.EducandoId, t => t.Email!);
        var rondas = (await db.InscripcionesRonda.AsNoTracking().Where(r => r.OrganizacionId == org && r.Ronda == ronda)
            .ToListAsync()).ToDictionary(r => r.EducandoId, r => r.Rama);

        var vistas = new List<VistaFilaAsde>();
        var incidencias = lote.Incidencias.ToList();
        var destinos = new Dictionary<Guid, Guid?>();
        foreach (var fila in lote.Filas)
        {
            porPersona.TryGetValue(fila.PersonaId, out var origen);
            porNumero.TryGetValue(fila.Numero, out var numero);
            var identificador = origen?.EducandoId ?? origen?.AdultoId;
            var titularDelNumero = numero?.EducandoId ?? numero?.AdultoId;
            var id = identificador ?? titularDelNumero;
            var titular = id is Guid actual ? porId.GetValueOrDefault(actual) : null;
            var seccion = fila.Rama?.ObtenerNombre() ?? "Scouters";
            var motivo = MotivoDeRevision();
            destinos.Add(fila.PersonaId, id);
            if (motivo != null)
            {
                incidencias.Add(new("Membresías", fila.Fila, motivo));
                vistas.Add(new(fila.PersonaId, fila.Fila, fila.NombreCompleto, fila.Numero, seccion, EstadoFilaAsde.Revisar, [], motivo));
                continue;
            }

            if (titular == null)
            {
                var datosAlta = new List<CambioAsde> { new("Fecha de alta en ASDE", null, fila.FechaAlta.ToString("dd/MM/yyyy")) };
                if (fila.FechaNacimiento is { } nacimiento)
                    datosAlta.Add(new("Fecha de nacimiento", null, nacimiento.ToString("dd/MM/yyyy")));
                if (fila.Dni is not null)
                    datosAlta.Add(new("DNI / NIE", null, "Registrar documento"));
                foreach (var tutor in fila.Tutores)
                    datosAlta.Add(new($"Tutor {tutor.Posicion} · contacto declarado", null,
                        DescribirContacto(tutor.Nombre, tutor.Correo, tutor.Telefono)));
                vistas.Add(new(fila.PersonaId, fila.Fila, fila.NombreCompleto, fila.Numero, seccion, EstadoFilaAsde.Alta, datosAlta,
                    fila.EsEducando ? "Tutoría pendiente de confirmar en Secretaría." : "Ficha de adulto sin acceso al portal."));
                continue;
            }

            var cambios = new List<CambioAsde>();
            if (origen == null) cambios.Add(new("Vínculo con ASDE", "Sin vínculo", "Vincular"));
            AgregarCambio(cambios, "Fecha de alta en ASDE", origen?.FechaAlta.ToString("dd/MM/yyyy"), fila.FechaAlta.ToString("dd/MM/yyyy"));
            if (origen != null && origen.MembresiaId != fila.MembresiaId)
                cambios.Add(new("Membresía de ASDE", "Registro anterior", "Actualizar referencia"));
            AgregarCambio(cambios, "Número de socio", numeroTitular.GetValueOrDefault(titular.Id), fila.Numero);
            if (fila.EsEducando)
            {
                AgregarCambio(cambios, "Nombre", titular.Nombre, fila.Nombre);
                AgregarCambio(cambios, "Apellidos", titular.Apellidos, fila.Apellidos);
                AgregarCambio(cambios, "Fecha de nacimiento", titular.FechaNacimiento?.ToString("dd/MM/yyyy"), fila.FechaNacimiento?.ToString("dd/MM/yyyy"));
                if (fila.Dni is not null)
                {
                    if (string.IsNullOrWhiteSpace(titular.Dni))
                        cambios.Add(new("DNI / NIE", "Sin registrar", "Registrar documento"));
                    else if (LectorAsde.NormalizarDni(titular.Dni.Trim()) != fila.Dni)
                        incidencias.Add(new("Membresías", fila.Fila,
                            "El documento de ASDE difiere del registrado en WebScout. Se conserva el de WebScout."));
                }
                AgregarCambio(cambios, "Rama", titular.Rama?.ObtenerNombre(), seccion);
                AgregarCambio(cambios, $"Rama de la ronda {ronda}",
                    rondas.TryGetValue(titular.Id, out var anterior) ? anterior.ObtenerNombre() : null, seccion);

                foreach (var tutor in fila.Tutores)
                {
                    tutores.TryGetValue((titular.Id, tutor.Posicion), out var previo);
                    AgregarCambio(cambios, $"Tutor {tutor.Posicion} · contacto declarado",
                        DescribirContacto(previo?.Nombre, previo?.Correo, previo?.Telefono),
                        DescribirContacto(tutor.Nombre, tutor.Correo, tutor.Telefono));
                }
            }
            else
            {
                AgregarCambio(cambios, "Nombre completo", titular.NombreCompleto, fila.NombreCompleto);
            }

            var vinculados = correosVinculados[titular.Id];
            var contactoDistinto = vinculados.Any() && fila.Tutores.Any(t => t.Correo != null &&
                !vinculados.Contains(t.Correo, StringComparer.OrdinalIgnoreCase));
            vistas.Add(new(fila.PersonaId, fila.Fila, fila.NombreCompleto, fila.Numero, seccion,
                cambios.Count == 0 ? EstadoFilaAsde.SinCambios : EstadoFilaAsde.Cambio, cambios,
                contactoDistinto ? "ASDE indica un correo diferente a las tutelas vinculadas. Compruebe el contacto en el censo." : null));

            string? MotivoDeRevision()
            {
                if (porMembresia.TryGetValue(fila.MembresiaId, out var previa) && previa.PersonaId != fila.PersonaId)
                    return "La membresía ya está vinculada a otra persona.";
                if (identificador != null && titularDelNumero != null && identificador != titularDelNumero)
                    return "El identificador de ASDE y el número nacional corresponden a fichas distintas.";
                if (id is Guid destino && porTitular.TryGetValue(destino, out var vinculo) && vinculo.PersonaId != fila.PersonaId)
                    return "La ficha encontrada ya está vinculada a otro identificador de persona de ASDE.";
                if (titular != null && titular.Rama.HasValue != fila.EsEducando)
                    return "El tipo de socio cambió entre educando y adulto. Revise el registro en el censo.";
                if (titular is { Activo: false } && fila.EsEducando)
                    return "El educando está de baja en WebScout. Revise su estado antes de volver a importar.";
                if (titular == null && porNombre[LectorAsde.Normalizar(fila.NombreCompleto)].Any(p => p.Rama.HasValue == fila.EsEducando))
                    return "Hay una ficha con el mismo nombre. Compruebe su identidad y asigne el número nacional en el censo si corresponde.";
                return null;
            }
        }

        var presentes = lote.PersonasConMembresiaActiva;
        var ausencias = origenes.Where(a => !presentes.Contains(a.PersonaId))
            .Select(a => porId[a.EducandoId ?? a.AdultoId!.Value])
            .Where(p => p.Activo || p.Rama == null)
            .Select(p => p.NombreCompleto).OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToArray();

        return new VistaImportacionAsde
        {
            Lote = lote, OrganizacionId = org, UsuarioId = actor, RondaActiva = ronda,
            Filas = vistas, Incidencias = incidencias, Ausencias = ausencias, Destinos = destinos
        };
    }

    private async Task AplicarFilaAsync(FilaAsde fila, Guid? destino, Guid org, string ronda, Guid actor, Guid loteId, VistaFilaAsde vista)
    {
        Guid? educandoId = null;
        Guid? adultoId = null;
        if (fila.Rama is RamaScout rama)
        {
            var educando = destino is Guid id
                ? await db.Educandos.SingleAsync(e => e.OrganizacionId == org && e.Id == id)
                : new Educando { OrganizacionId = org, Nombre = fila.Nombre, Apellidos = fila.Apellidos };
            educando.Nombre = fila.Nombre;
            educando.Apellidos = fila.Apellidos;
            educando.FechaNacimiento = fila.FechaNacimiento!.Value;
            if (fila.Dni is not null && string.IsNullOrWhiteSpace(educando.Dni))
                educando.Dni = fila.Dni;
            educando.RamaActual = rama;
            educando.FechaActualizacionUtc = DateTime.UtcNow;
            if (!destino.HasValue) db.Educandos.Add(educando);
            educandoId = educando.Id;

            var inscripcion = await db.InscripcionesRonda.SingleOrDefaultAsync(r => r.OrganizacionId == org &&
                r.EducandoId == educando.Id && r.Ronda == ronda);
            if (inscripcion == null)
            {
                inscripcion = new InscripcionRonda { OrganizacionId = org, EducandoId = educando.Id, Ronda = ronda };
                db.InscripcionesRonda.Add(inscripcion);
            }
            inscripcion.Rama = rama;
            foreach (var tutor in fila.Tutores)
            {
                var contacto = await db.ContactosTutorAsde.FindAsync(org, educando.Id, tutor.Posicion);
                if (contacto == null)
                {
                    contacto = new ContactoTutorAsde { OrganizacionId = org, EducandoId = educando.Id, Posicion = tutor.Posicion };
                    db.ContactosTutorAsde.Add(contacto);
                }
                contacto.Nombre = tutor.Nombre;
                contacto.Correo = tutor.Correo;
                contacto.Telefono = tutor.Telefono;
            }
        }
        else
        {
            var adulto = destino is Guid id
                ? await db.Users.SingleAsync(u => u.OrganizacionId == org && u.Id == id)
                : new UsuarioScout { Id = Guid.NewGuid(), OrganizacionId = org, NombreCompleto = fila.NombreCompleto, Activo = false };
            adulto.NombreCompleto = fila.NombreCompleto;
            if (!destino.HasValue) db.Users.Add(adulto);
            adultoId = adulto.Id;
        }

        var origen = await db.RegistrosAsde.FindAsync(org, fila.PersonaId);
        if (origen == null)
        {
            origen = new RegistroAsde { OrganizacionId = org, PersonaId = fila.PersonaId, EducandoId = educandoId, AdultoId = adultoId };
            db.RegistrosAsde.Add(origen);
        }
        origen.MembresiaId = fila.MembresiaId;
        origen.FechaAlta = fila.FechaAlta;

        var numero = await db.NumerosSocioAsde.SingleOrDefaultAsync(n => n.OrganizacionId == org &&
            (educandoId.HasValue ? n.EducandoId == educandoId : n.AdultoId == adultoId));
        if (numero == null)
        {
            db.NumerosSocioAsde.Add(new NumeroSocioAsde { OrganizacionId = org, Numero = fila.Numero, EducandoId = educandoId, AdultoId = adultoId });
        }
        else
        {
            numero.Numero = fila.Numero;
        }

        var titular = educandoId ?? adultoId!.Value;
        var periodos = await db.PeriodosDe(org, titular, !fila.EsEducando).ToListAsync();
        if (periodos.Count == 0)
            db.NuevoPeriodo(org, titular, !fila.EsEducando, fila.FechaAlta, OrigenPertenencia.Asde);
        else if (periodos.SingleOrDefault(p => p.Vigente) is { OrigenAlta: OrigenPertenencia.Asde } vigente)
            vigente.FechaAlta = fila.FechaAlta;

        db.AgregarEventoCenso(org, actor, titular, fila.EsEducando ? nameof(Educando) : nameof(UsuarioScout),
            destino.HasValue ? "FichaCensoActualizadaAsde" : "FichaCensoImportada", destino.HasValue ? null : fila.FechaAlta,
            OrigenPertenencia.Asde, $"Lote {loteId}. Campos: {string.Join(", ", vista.Cambios.Select(c => c.Campo))}");
    }

    private async Task<Guid> ExigirPermisoAsync()
    {
        var actor = await usuarioActual.ObtenerIdAsync();
        var alcance = await permisos.ObtenerAlcanceAsync();
        if (actor is not Guid id || tenant.CurrentTenantId == Guid.Empty || !alcance.GestionaCensoAdministrativo ||
            !await db.Users.AsNoTracking().AnyAsync(u => u.Id == id && u.Activo && u.OrganizacionId == tenant.CurrentTenantId))
        {
            throw new KeyNotFoundException("La importación de ASDE no está disponible para esta cuenta.");
        }
        return id;
    }

    private static void AgregarCambio(List<CambioAsde> cambios, string campo, string? actual, string? propuesto)
    {
        if (!string.Equals(actual, propuesto, StringComparison.Ordinal)) cambios.Add(new(campo, actual, propuesto));
    }

    private static string? DescribirContacto(string? nombre, string? correo, string? telefono) =>
        nombre == null && correo == null && telefono == null ? null : $"{nombre ?? "—"} · {correo ?? "—"} · {telefono ?? "—"}";

    private sealed record PersonaCenso(Guid Id, string Nombre, string? Apellidos, DateOnly? FechaNacimiento, RamaScout? Rama, bool Activo,
        string? Dni)
    {
        public string NombreCompleto => Apellidos == null ? Nombre : $"{Nombre} {Apellidos}";
    }
}
