using WebScout.Web.Common.Domain;
using WebScout.Web.Features.Participants.Domain;

namespace WebScout.Web.Features.Participants.Tutores;

public sealed class InvitacionTutor : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizacionId { get; set; }
    public required string Correo { get; set; }
    public required string CorreoNormalizado { get; set; }
    public required string Nombre { get; set; }
    public string? Telefono { get; set; }
    public required string Huella { get; set; }
    public DateTime CaducaUtc { get; set; }
    public DateTime? AceptadaUtc { get; set; }
    public Guid? TutorId { get; set; }
}

public sealed class TutelaInvitada : ITenantScopedEntity
{
    public Guid OrganizacionId { get; set; }
    public Guid InvitacionId { get; set; }
    public Guid EducandoId { get; set; }
    public int PosicionContacto { get; set; }
    public VinculoTutela Vinculo { get; set; }
    public bool AutorizaActividades { get; set; }
    public bool RecibeComunicaciones { get; set; }
}

public sealed record DatosInvitacionTutor(string Nombre, string Correo, string? Telefono, VinculoTutela Vinculo,
    bool AutorizaActividades, bool RecibeComunicaciones);
