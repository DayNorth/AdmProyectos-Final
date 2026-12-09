using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api;

internal static class CodigosEstado
{
    // Estos valores también existen en las bases creadas con la primera migración.
    internal static string Guardar(EstadoPedido estado) => estado switch
    {
        EstadoPedido.Pendiente => "Pending",
        EstadoPedido.EnPreparacion => "Preparing",
        EstadoPedido.ListoParaEntrega => "Ready",
        EstadoPedido.EnCamino => "OnTheWay",
        EstadoPedido.Entregado => "Delivered",
        EstadoPedido.Cancelado => "Cancelled",
        _ => throw new ArgumentOutOfRangeException(nameof(estado))
    };

    internal static EstadoPedido Leer(string codigo) => codigo.ToUpperInvariant() switch
    {
        "PENDING" => EstadoPedido.Pendiente,
        "PREPARING" => EstadoPedido.EnPreparacion,
        "READY" => EstadoPedido.ListoParaEntrega,
        "ONTHEWAY" => EstadoPedido.EnCamino,
        "DELIVERED" => EstadoPedido.Entregado,
        "CANCELLED" => EstadoPedido.Cancelado,
        _ => throw new InvalidOperationException($"Código de estado desconocido: {codigo}.")
    };
}
