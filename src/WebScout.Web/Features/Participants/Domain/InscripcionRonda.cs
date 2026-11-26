using WebScout.Web.Common.Domain;
using WebScout.Web.Features.Identity.Domain;

namespace WebScout.Web.Features.Participants.Domain;

public sealed class InscripcionRonda : ITenantScopedEntity
{
    public Guid OrganizacionId { get; set; }
    public Guid EducandoId { get; set; }
    public required string Ronda { get; set; }
    public RamaScout Rama { get; set; }
}
