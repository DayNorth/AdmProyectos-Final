using System.Text.Json;
using System.Text.Json.Serialization;

namespace PetaloVerde.Api.Http;

internal static class ContratoHttp
{
    internal static void Configurar(JsonSerializerOptions opciones)
    {
        opciones.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        opciones.Converters.Add(new JsonStringEnumConverter(null, allowIntegerValues: false));
    }
}
