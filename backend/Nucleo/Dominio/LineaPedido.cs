namespace PetaloVerde.Nucleo.Dominio;

public sealed class LineaPedido
{
    public int Id { get; set; }
    public int ProductoId { get; init; }
    public Producto Producto { get; set; } = null!;
    public int Cantidad { get; init; }
    public decimal PrecioUnitario { get; init; }
    public decimal? CostoUnitario { get; set; }
    public bool CostoSimulado { get; set; }
    public List<AsignacionLote> Asignaciones { get; init; } = [];
}
