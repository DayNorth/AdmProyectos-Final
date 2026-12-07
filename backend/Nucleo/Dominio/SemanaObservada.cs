namespace PetaloVerde.Nucleo.Dominio;

public sealed class SemanaObservada
{
    public DateOnly Semana { get; init; }
    public required string Origen { get; init; }
    public string? Evento { get; init; }
}
