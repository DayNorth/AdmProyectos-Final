namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record PlanRutas(DateOnly Fecha, string Deposito, double LatitudDeposito, double LongitudDeposito,
    IReadOnlyList<RutaPropuesta> Rutas, IReadOnlyList<EntregaSinRuta> SinRuta,
    IReadOnlyList<RutaPropuesta> RutasNormales, IReadOnlyList<EntregaSinRuta> SinRutaNormal)
{
    public IReadOnlyList<string> VehiculosOcupados { get; init; } = [];
}
