using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Http;

internal sealed class ProteccionHttp(RequestDelegate siguiente, ILogger<ProteccionHttp> registro)
{
    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            if (contexto.Request.Path.StartsWithSegments("/api"))
            {
                contexto.Response.Headers.CacheControl = "no-store";
                if (!HttpMethods.IsGet(contexto.Request.Method) && contexto.Request.Headers["X-Petalo-Solicitud"] != "1")
                {
                    await Results.Problem("La solicitud requiere el encabezado de la aplicación.", statusCode: 403).ExecuteAsync(contexto);
                    return;
                }
            }
            await siguiente(contexto);
        }
        catch (ExcepcionNegocio error)
        {
            await Results.Problem(error.Message, statusCode: error.Estado).ExecuteAsync(contexto);
        }
        catch (BadHttpRequestException error)
        {
            await Results.Problem("Revisá el formato o los datos de la solicitud.", statusCode: error.StatusCode).ExecuteAsync(contexto);
        }
        catch (Exception error) when (!contexto.Response.HasStarted && !contexto.RequestAborted.IsCancellationRequested)
        {
            registro.LogError(error, "Error al procesar {Path}", contexto.Request.Path);
            await Results.Problem("No pudimos completar la solicitud. Intentá de nuevo.", statusCode: 500).ExecuteAsync(contexto);
        }
    }
}
