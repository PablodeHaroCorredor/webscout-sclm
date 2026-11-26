using WebScout.Web.Common.Domain;

namespace WebScout.Web.Features.Participants.ImportarAsde;

public sealed class RegistroAsde : ITenantScopedEntity
{
    public Guid OrganizacionId { get; set; }
    public Guid PersonaId { get; set; }
    public Guid MembresiaId { get; set; }
    public Guid? EducandoId { get; set; }
    public Guid? AdultoId { get; set; }
    public DateOnly FechaAlta { get; set; }
}

public sealed class ContactoTutorAsde : ITenantScopedEntity
{
    public Guid OrganizacionId { get; set; }
    public Guid EducandoId { get; set; }
    public int Posicion { get; set; }
    public string? Nombre { get; set; }
    public string? Correo { get; set; }
    public string? Telefono { get; set; }
    public Guid? TutorVinculadoId { get; set; }
}
