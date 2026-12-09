using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion;

public static class CalendarioDemanda
{
    public const string NAVIDAD = "Navidad";
    public const string FIN_DE_ANO = "Fin de año";
    public const string SAN_VALENTIN = "San Valentín";
    public const string DIA_DEL_PADRE = "Día del Padre";
    public const string DIA_DE_LA_MADRE = "Día de la Madre";

    // Fechas fijas en Costa Rica. Si dos caen en la misma semana, gana la primera de la lista.
    private static readonly (int Mes, int Dia, string Nombre)[] FESTIVOS =
    [
        (12, 31, FIN_DE_ANO), (12, 25, NAVIDAD), (2, 14, SAN_VALENTIN), (3, 19, DIA_DEL_PADRE), (8, 15, DIA_DE_LA_MADRE),
    ];

    public static DateOnly InicioHistorico(DateOnly corte) => Reglas.Lunes(corte.AddYears(-3));

    public static string? Temporada(DateOnly semana)
    {
        var fin = semana.AddDays(7);
        foreach (var (mes, dia, nombre) in FESTIVOS)
        {
            var fecha = new DateOnly(semana.Year, mes, dia);
            if (fecha >= semana && fecha < fin)
                return nombre;
        }
        return null;
    }
}
