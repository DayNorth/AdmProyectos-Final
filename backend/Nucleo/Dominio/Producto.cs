namespace PetaloVerde.Nucleo.Dominio;

public sealed class Producto
{
    public int Id { get; set; }
    public required string Nombre { get; init; }
    public required string Categoria { get; init; }
    public required string Descripcion { get; init; }
    public decimal Precio { get; set; }
    public decimal? CostoUnitario { get; set; }
    public bool CostoSimulado { get; set; }
    public int StockMinimo { get; init; }
    public DateOnly DisponibleDesde { get; init; }
}
