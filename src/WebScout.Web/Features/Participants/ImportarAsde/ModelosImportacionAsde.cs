using WebScout.Web.Features.Identity.Domain;

namespace WebScout.Web.Features.Participants.ImportarAsde;

public sealed record IncidenciaAsde(string Archivo, long Fila, string Motivo);

internal sealed record TutorDeclaradoAsde(int Posicion, string? Nombre, string? Correo, string? Telefono);
internal sealed record FilaAsde(
    long Fila, Guid PersonaId, Guid MembresiaId, string Numero, string Nombre, string Apellidos,
    DateOnly FechaAlta, DateOnly? FechaNacimiento, RamaScout? Rama, string? Dni, IReadOnlyList<TutorDeclaradoAsde> Tutores)
{
    public string NombreCompleto => $"{Nombre} {Apellidos}";
    public bool EsEducando => Rama.HasValue;
}

internal sealed record LoteAsde(
    string HuellaMembresias, string HuellaPersonas, IReadOnlyList<FilaAsde> Filas,
    IReadOnlyList<IncidenciaAsde> Incidencias, IReadOnlySet<Guid> PersonasConMembresiaActiva,
    int MembresiasInactivas, int PersonasSinMembresia);

public enum EstadoFilaAsde { Alta, Cambio, SinCambios, Revisar }

public sealed record CambioAsde(string Campo, string? Actual, string? Propuesto);

public sealed record VistaFilaAsde(
    Guid PersonaId, long Fila, string Nombre, string NumeroSocio, string Seccion, EstadoFilaAsde Estado,
    IReadOnlyList<CambioAsde> Cambios, string? Observacion = null);

public sealed class VistaImportacionAsde
{
    internal LoteAsde Lote { get; init; } = null!;
    internal Guid OrganizacionId { get; init; }
    internal Guid UsuarioId { get; init; }
    internal string RondaActiva { get; init; } = "";
    internal IReadOnlyDictionary<Guid, Guid?> Destinos { get; init; } = new Dictionary<Guid, Guid?>();
    public required IReadOnlyList<VistaFilaAsde> Filas { get; init; }
    public required IReadOnlyList<IncidenciaAsde> Incidencias { get; init; }
    public required IReadOnlyList<string> Ausencias { get; init; }
    public int MembresiasInactivas => Lote.MembresiasInactivas;
    public int PersonasSinMembresia => Lote.PersonasSinMembresia;
}

public sealed record ResultadoImportacionAsde(int Altas, int Cambios);
