using Microsoft.EntityFrameworkCore;
using WebScout.Web.Features.Administration.Domain;
using WebScout.Web.Features.Participants.Domain;

namespace WebScout.Web.Infrastructure.Persistence;

internal static class RondasDelCenso
{
    public static async Task<string> ObtenerRondaActivaAsync(this WebScoutDbContext db, Guid organizacionId,
        CancellationToken cancellationToken = default)
    {
        var ronda = await db.ConfiguracionesGrupo.Where(c => c.OrganizacionId == organizacionId)
            .Select(c => c.RondaSolarActiva).SingleOrDefaultAsync(cancellationToken);
        return ronda ?? new ConfiguracionGrupo().RondaSolarActiva;
    }

    public static async Task RegistrarRondaInicialAsync(this WebScoutDbContext db, Educando educando,
        CancellationToken cancellationToken = default)
    {
        educando.Rondas.Add(new InscripcionRonda
        {
            OrganizacionId = educando.OrganizacionId,
            EducandoId = educando.Id,
            Ronda = await db.ObtenerRondaActivaAsync(educando.OrganizacionId, cancellationToken),
            Rama = educando.RamaActual
        });
    }
}
