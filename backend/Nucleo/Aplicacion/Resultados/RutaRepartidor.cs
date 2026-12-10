using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record ParadaReparto(int PedidoId, string Cliente, string Direccion, EstadoPedido Estado, TimeOnly? LlegadaEstimada);

public sealed record RutaRepartidor(string Vehiculo, IReadOnlyList<ParadaReparto> Paradas,
    IReadOnlyList<ParadaReparto> OtrasEnCamino, IReadOnlyList<ParadaReparto> Express);
