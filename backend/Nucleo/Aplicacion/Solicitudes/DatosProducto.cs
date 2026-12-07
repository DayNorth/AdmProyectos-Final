namespace PetaloVerde.Nucleo.Aplicacion.Solicitudes;

public sealed record DatosProducto(string? Nombre, string? Categoria, string? Descripcion, decimal Precio, int StockMinimo,
    decimal? CostoUnitario = null);
