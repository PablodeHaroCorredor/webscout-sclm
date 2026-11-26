using WebScout.Web.Common.Domain;

namespace WebScout.Web.Features.Participants.Domain;

public sealed class TutelaEducando : ITenantScopedEntity
{
    public Guid OrganizacionId { get; set; }
    public Guid EducandoId { get; set; }
    public Guid TutorId { get; set; }
    public VinculoTutela Vinculo { get; set; }
    public bool AccesoPortal { get; set; }
    public bool AutorizaActividades { get; set; }
    public bool RecibeComunicaciones { get; set; }

    public static TutelaEducando Inicial(Educando educando) => new()
    {
        OrganizacionId = educando.OrganizacionId,
        EducandoId = educando.Id,
        TutorId = educando.TutorLegalId ?? throw new InvalidOperationException("El educando todavía no tiene tutor principal."),
        Vinculo = VinculoTutela.TutorLegal,
        AccesoPortal = true,
        AutorizaActividades = true,
        RecibeComunicaciones = true
    };
}

public enum VinculoTutela
{
    TutorLegal,
    Madre,
    Padre,
    Otro
}
