using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Http;

internal sealed record DetalleCliente(Cliente Cliente, IReadOnlyList<Pedido> Pedidos, decimal TotalCompras);
