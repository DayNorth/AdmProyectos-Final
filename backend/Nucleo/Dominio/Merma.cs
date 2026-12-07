namespace PetaloVerde.Nucleo.Dominio;

public sealed class Merma
{
    public int Id { get; set; }
    public int LoteId { get; init; }
    public int Cantidad { get; init; }
    public DateOnly FechaRegistro { get; init; }
    public required string Motivo { get; init; }
}
