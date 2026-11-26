using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;

namespace WebScout.Web.Features.Participants.Tutores;

public static class ActivacionTutorEndpoints
{
    public static IEndpointRouteBuilder MapActivacionTutor(this IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/activar-tutor", async (
            [FromForm] string? codigo, [FromForm] string? clave, [FromForm] string? confirmacion,
            HttpContext http, IAntiforgery antiforgery, ServicioInvitacionTutor invitaciones) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            try { await antiforgery.ValidateRequestAsync(http); }
            catch (AntiforgeryValidationException) { return Results.BadRequest(); }

            if (string.IsNullOrWhiteSpace(codigo))
                return Results.Redirect("/activar-tutor?estado=no-disponible");
            if (clave == null || clave != confirmacion)
                return Results.Redirect("/activar-tutor?estado=contrasena");

            var resultado = await invitaciones.ActivarAsync(codigo, clave);
            return Results.Redirect(resultado switch
            {
                ResultadoActivacionTutor.Correcta => "/activar-tutor?estado=activada",
                ResultadoActivacionTutor.ContrasenaNoValida => "/activar-tutor?estado=contrasena",
                _ => "/activar-tutor?estado=no-disponible"
            });
        }).AllowAnonymous();
        return app;
    }
}
