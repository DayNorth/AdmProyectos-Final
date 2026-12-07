namespace PetaloVerde.Nucleo.Dominio;

public sealed class Lote
{
    public int Id { get; set; }
    public int ProductoId { get; init; }
    public DateOnly FechaIngreso { get; init; }
    public int Cantidad { get; set; }
}
