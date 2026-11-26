using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using WebScout.Web.Features.Audit.Services;
using WebScout.Web.Features.Identity.Domain;
using WebScout.Web.Features.Dossier.Services;

namespace WebScout.Web.Features.Dossier.Endpoints;

public static class DossierEndpoints
{
    public static IEndpointRouteBuilder MapDossierEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/actividades/{actividadId:guid}/asistencia/csv", async (
            Guid actividadId,
            IServicioDossierAsistencia servicioDossier,
            IServicioAuditoria servicioAuditoria,
            ClaimsPrincipal usuario) =>
        {
            if (!usuario.IsInRole(RolesScout.Scouter) && !usuario.IsInRole(RolesScout.Coordinacion) &&
                !usuario.IsInRole(RolesScout.Administracion))
            {
                return Results.NotFound();
            }

            try
            {
                var csv = await servicioDossier.GenerarCsvAsistenciaAsync(actividadId);
                var utf8Bom = Encoding.UTF8.GetPreamble();
                var csvBytes = Encoding.UTF8.GetBytes(csv);
                var fullBytes = new byte[utf8Bom.Length + csvBytes.Length];
                Buffer.BlockCopy(utf8Bom, 0, fullBytes, 0, utf8Bom.Length);
                Buffer.BlockCopy(csvBytes, 0, fullBytes, utf8Bom.Length, csvBytes.Length);

                // Registrar auditoría de exportación de datos sanitarios y de asistencia
                await servicioAuditoria.RegistrarAsync(
                    accion: "ExportacionDossierAsistenciaCsv",
                    tipoRecurso: "ActividadScout",
                    recursoId: actividadId.ToString(),
                    detalles: "Exportación de nómina de asistencia con datos médicos");

                return Results.File(
                    fullBytes,
                    contentType: "text/csv; charset=utf-8",
                    fileDownloadName: $"asistencia_actividad_{DateTime.UtcNow:yyyyMMdd}.csv");
            }
            catch (Exception ex)
            {
                return Results.BadRequest(ex.Message);
            }
        })
        .RequireAuthorization();

        return endpoints;
    }
}
