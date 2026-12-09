namespace PetaloVerde.Nucleo.Dominio;

public static class Reglas
{
    public const int MINUTOS_SERVICIO_ENTREGA = 10;

    public static bool UbicacionValida(double? latitud, double? longitud) =>
        latitud is >= -90 and <= 90 && longitud is >= -180 and <= 180;

    public static void ValidarPlanificacionEntrega(double? latitud, double? longitud, TimeOnly? inicio, TimeOnly? fin)
    {
        if (!UbicacionValida(latitud, longitud))
            throw new ExcepcionNegocio("Marcá una ubicación válida para la entrega.");
        if (inicio is null || fin is null || fin.Value.ToTimeSpan() - inicio.Value.ToTimeSpan() < TimeSpan.FromMinutes(MINUTOS_SERVICIO_ENTREGA))
            throw new ExcepcionNegocio("Ingresá una franja de entrega de al menos 10 minutos, dentro del mismo día.");
    }
    public static DateOnly Hoy(TimeProvider reloj) =>
        DateOnly.FromDateTime(reloj.GetUtcNow().ToOffset(TimeSpan.FromHours(-6)).DateTime);

    public static TimeOnly HoraCostaRica(TimeProvider reloj) =>
        TimeOnly.FromDateTime(reloj.GetUtcNow().ToOffset(TimeSpan.FromHours(-6)).DateTime);

    public static string Obligatorio(string? valor, int longitudMaxima, string etiqueta)
    {
        var texto = valor?.Trim();
        if (string.IsNullOrEmpty(texto) || texto.Length > longitudMaxima)
            throw new ExcepcionNegocio($"{etiqueta} debe tener entre 1 y {longitudMaxima} caracteres.");
        return texto;
    }

    public static string Opcional(string? valor, int longitudMaxima, string etiqueta) =>
        string.IsNullOrWhiteSpace(valor) ? "" : Obligatorio(valor, longitudMaxima, etiqueta);

    public static DateOnly Lunes(DateOnly fecha) => fecha.AddDays(-((int)fecha.DayOfWeek + 6) % 7);
}
