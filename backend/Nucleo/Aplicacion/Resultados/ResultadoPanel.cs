using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record ResultadoPanel(DateOnly Desde, DateOnly Hasta, int Pedidos, int ProductosDisponibles,
    IReadOnlyList<ExistenciaProducto> Alertas, ResumenVentas Ventas, IReadOnlyList<ConteoEstado> PorEstado, IReadOnlyList<Pedido> PedidosRecientes);
