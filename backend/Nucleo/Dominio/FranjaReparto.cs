namespace PetaloVerde.Nucleo.Dominio;

public sealed record FranjaReparto(string Codigo, string Nombre, TimeOnly Inicio, TimeOnly Fin)
{
    public const string EXPRESS = "express";
    public static IReadOnlyList<FranjaReparto> REGULARES { get; } = Array.AsReadOnly<FranjaReparto>(
    [
        new("manana", "Mañana", new(8, 30), new(11, 30)),
        new("mediodia", "Mediodía", new(11, 30), new(14, 15)),
        new("tarde", "Tarde", new(14, 15), new(17, 0))
    ]);
    public static IReadOnlyList<string> VEHICULOS { get; } = Array.AsReadOnly<string>(["Carro", "Motocicleta"]);

    public void ValidarAbierta(DateOnly fecha, DateOnly hoy, TimeOnly ahora)
    {
        if (Codigo != EXPRESS && fecha == hoy && ahora >= Fin)
            throw new ExcepcionNegocio($"La franja {Nombre} ya cerró para hoy. Elegí otra franja o una fecha posterior.");
    }

    public static FranjaReparto Buscar(string? codigo) => REGULARES.SingleOrDefault(franja => franja.Codigo == codigo)
        ?? throw new ExcepcionNegocio("Seleccioná una franja regular de entrega.");

    public static FranjaReparto? Inferir(TimeOnly? inicio, TimeOnly? fin) =>
        REGULARES.FirstOrDefault(franja => inicio >= franja.Inicio && fin <= franja.Fin && fin > inicio);

    public static FranjaReparto BuscarPorHora(TimeOnly hora) =>
        REGULARES.FirstOrDefault(franja => hora >= franja.Inicio && hora < franja.Fin)
        ?? throw new ExcepcionNegocio("Programá la entrega desde las 08:30 y antes de las 17:00.");

    public static FranjaReparto Resolver(string? codigo, TimeOnly? inicio, TimeOnly? fin)
    {
        if (codigo == EXPRESS)
            return new(EXPRESS, "Express", REGULARES[0].Inicio, REGULARES[^1].Fin);
        if (codigo is not null)
            return Buscar(codigo);
        var regular = Inferir(inicio, fin) ?? throw new ExcepcionNegocio("Seleccioná la franja de entrega.");
        return regular with { Inicio = inicio!.Value, Fin = fin!.Value };
    }
}
