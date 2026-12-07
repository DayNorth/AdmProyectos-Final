namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record RutaPropuesta(string Vehiculo, TimeOnly Salida, TimeOnly Regreso, double Kilometros,
    int MinutosViaje, IReadOnlyList<ParadaRuta> Paradas)
{
    public int MinutosDuracion => (int)Math.Ceiling((Regreso - Salida).TotalMinutes);
}
