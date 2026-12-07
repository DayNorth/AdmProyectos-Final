namespace PetaloVerde.Nucleo.Dominio;

public static class Reglas
{
    public static DateOnly Hoy(TimeProvider reloj) =>
        DateOnly.FromDateTime(reloj.GetUtcNow().ToOffset(TimeSpan.FromHours(-6)).DateTime);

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
