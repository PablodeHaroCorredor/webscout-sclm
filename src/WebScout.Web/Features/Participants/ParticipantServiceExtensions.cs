using WebScout.Web.Features.Participants.Censo;
using WebScout.Web.Features.Participants.ImportarAsde;
using WebScout.Web.Features.Participants.Tutores;
using WebScout.Web.Features.Participants.Services;
using WebScout.Web.Infrastructure.Outbox.Services;

namespace WebScout.Web.Features.Participants;

public static class ParticipantServiceExtensions
{
    public static IServiceCollection AddParticipantFeatures(this IServiceCollection services)
    {
        services.AddScoped<ServicioEducandos>();
        services.AddScoped<IServicioEducandos>(sp => sp.GetRequiredService<ServicioEducandos>());
        services.AddScoped<IParticipantService>(sp => sp.GetRequiredService<ServicioEducandos>());
        services.AddScoped<IServicioGestionSeccion, ServicioGestionSeccion>();
        services.AddScoped<ServicioCensoSecretaria>();
        services.AddScoped<ServicioImportacionAsde>();
        services.AddScoped<ServicioInvitacionTutor>();
        services.AddSingleton<ProtectorAvisoActivacion>();
        return services;
    }
}
