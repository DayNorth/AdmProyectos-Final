namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record ResumenVentas(decimal Ventas, int Pedidos, decimal? TicketPromedio,
    IReadOnlyList<VentasSemanales> PorSemana, IReadOnlyList<VentasCategoria> PorCategoria, IReadOnlyList<VentasProducto> PorProducto,
    decimal? CostoVentas, decimal? MargenBruto, decimal? PorcentajeMargenBruto, int LineasSinCosto, bool IncluyeCostosSimulados);
