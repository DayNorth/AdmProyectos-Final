using System.Text.Json;
using System.Text.Json.Serialization;

namespace PetaloVerde.Api.Http;

internal static class ContratoHttp
{
    internal static void Configurar(JsonSerializerOptions opciones)
    {
        opciones.PropertyNamingPolicy = new NombresContratoJson();
        opciones.Converters.Add(new JsonStringEnumConverter(new NombresEstadosJson(), allowIntegerValues: false));
    }
}
