using WebScout.Web.Common.Domain;

namespace WebScout.Web.Features.Participants.Domain;

public sealed class PeriodoPertenencia : ITenantScopedEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizacionId { get; set; }
    public Guid? EducandoId { get; set; }
    public Guid? AdultoId { get; set; }
    public DateOnly? FechaAlta { get; set; }
    public DateOnly? FechaBaja { get; set; }
    public string? MotivoBaja { get; set; }
    public bool Vigente { get; set; } = true;
    public string OrigenAlta { get; set; } = OrigenPertenencia.WebScout;
}

public static class OrigenPertenencia
{
    public const string WebScout = "WebScout";
    public const string Asde = "ASDE";
    public const string Historico = "Histórico";
}
