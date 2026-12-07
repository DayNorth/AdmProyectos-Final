namespace PetaloVerde.Nucleo.Dominio;

public sealed class Cliente
{
    public int Id { get; set; }
    public required string Nombre { get; init; }
    public required string Correo { get; init; }
    public required string Telefono { get; init; }
    public required string Direccion { get; init; }
}
