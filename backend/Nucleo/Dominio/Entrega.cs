namespace PetaloVerde.Nucleo.Dominio;

public sealed class Entrega
{
    public int Id { get; set; }
    public required string Direccion { get; init; }
    public DateOnly FechaProgramada { get; init; }
    public TimeOnly HoraProgramada { get; init; }
    public required string Responsable { get; init; }
    public EstadoPedido Estado { get; set; }
    public DateTimeOffset? FechaEntrega { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public TimeOnly? VentanaInicio { get; set; }
    public TimeOnly? VentanaFin { get; set; }
}
