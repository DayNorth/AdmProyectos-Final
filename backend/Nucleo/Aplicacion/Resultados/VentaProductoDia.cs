namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record VentaProductoDia(DateOnly Fecha, int ProductoId, long Cantidad);
