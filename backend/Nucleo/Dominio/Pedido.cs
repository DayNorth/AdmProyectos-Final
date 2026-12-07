namespace PetaloVerde.Nucleo.Dominio;

public sealed class Pedido
{
    public int Id { get; set; }
    public Guid ClaveConfirmacion { get; init; }
    public int ClienteId { get; init; }
    public Cliente Cliente { get; set; } = null!;
    public DateOnly FechaPedido { get; init; }
    public required string Canal { get; init; }
    public decimal Total { get; init; }
    public EstadoPedido Estado { get; set; }
    public List<LineaPedido> Lineas { get; init; } = [];
    public Entrega? Entrega { get; set; }
}
