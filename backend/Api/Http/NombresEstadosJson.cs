using System.Text.Json;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Http;

internal sealed class NombresEstadosJson : JsonNamingPolicy
{
    public override string ConvertName(string nombre) => nombre switch
    {
        nameof(AccionPedido.Preparar) => "Prepare",
        nameof(AccionPedido.MarcarListo) => "MarkReady",
        nameof(AccionPedido.Iniciar) => "Start",
        nameof(AccionPedido.Completar) => "Complete",
        nameof(AccionPedido.Cancelar) => "Cancel",
        nameof(AccionPedido.RegistrarRegreso) => "ReturnToWarehouse",
        _ when Enum.TryParse<EstadoPedido>(nombre, out var estado) => CodigosEstado.Guardar(estado),
        _ => nombre
    };
}
