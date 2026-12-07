using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record ResultadoReporte(PeriodoReporte Periodo, ResumenVentas Resumen, IReadOnlyList<Pedido> Pedidos);
