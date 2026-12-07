namespace PetaloVerde.Nucleo.Dominio;

public sealed class AsignacionLote
{
    public int Id { get; set; }
    public int LoteId { get; init; }
    public int Cantidad { get; init; }
}
