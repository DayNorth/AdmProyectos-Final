using PetaloVerde.Nucleo.Aplicacion;

namespace PetaloVerde.Api.Procesos;

internal sealed class GeneradorPronosticos(IServiceScopeFactory ambitos, ILogger<GeneradorPronosticos> registro) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken cancelacion)
    {
        using var temporizador = new PeriodicTimer(TimeSpan.FromHours(6));
        do
        {
            try
            {
                await using var alcance = ambitos.CreateAsyncScope();
                var reportes = alcance.ServiceProvider.GetRequiredService<ServicioReportes>();
                await reportes.GenerarPronosticosSemanales(cancelacion);
            }
            catch (Exception error) when (!cancelacion.IsCancellationRequested)
            {
                registro.LogError(error, "Error al generar los pronósticos semanales.");
            }
        } while (await temporizador.WaitForNextTickAsync(cancelacion));
    }
}
