namespace PetaloVerde.Nucleo.Dominio;

public sealed class Entrega
{
    public const string SIN_ASIGNAR = "Sin asignar";
    public int Id { get; set; }
    public required string Direccion { get; init; }
    public DateOnly FechaProgramada { get; init; }
    public TimeOnly HoraProgramada { get; set; }
    public required string Responsable { get; set; }
    public EstadoPedido Estado { get; set; }
    public DateTimeOffset? FechaEntrega { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public TimeOnly? VentanaInicio { get; set; }
    public TimeOnly? VentanaFin { get; set; }
    public string? Franja { get; set; }
    public string? VehiculoExpress { get; set; }
    // Los asigna el sistema: quién la lleva, en qué puesto de su ruta y a qué hora estimada.
    public string? Vehiculo { get; set; }
    public int? OrdenRuta { get; set; }
    public TimeOnly? LlegadaEstimada { get; set; }
    public DateTimeOffset? RegresoBodega { get; set; }

    public string? FranjaOperativa => Franja ?? FranjaReparto.Inferir(VentanaInicio, VentanaFin)?.Codigo;
}
