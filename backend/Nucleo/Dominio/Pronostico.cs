namespace PetaloVerde.Nucleo.Dominio;

public sealed class Pronostico
{
    public int ProductoId { get; init; }
    public DateOnly Semana { get; init; }
    public DateOnly Corte { get; set; }
    public decimal Cantidad { get; set; }
    public string? Metodo { get; init; }
}
