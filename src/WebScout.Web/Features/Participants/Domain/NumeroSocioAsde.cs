using WebScout.Web.Common.Domain;

namespace WebScout.Web.Features.Participants.Domain;

public sealed class NumeroSocioAsde : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizacionId { get; set; }
    public required string Numero { get; set; }
    public Guid? EducandoId { get; set; }
    public Guid? AdultoId { get; set; }
}
