using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion;

public static class CalendarioDemanda
{
    public const string NAVIDAD = "Navidad";
    public const string FIN_DE_ANO = "Fin de año";

    public static DateOnly InicioHistorico(DateOnly corte) => Reglas.Lunes(corte.AddYears(-3));

    public static string? Temporada(DateOnly semana)
    {
        var diciembre = new DateOnly(semana.Year, 12, 1);
        var fin = semana.AddDays(7);
        if (diciembre.AddDays(30) >= semana && diciembre.AddDays(30) < fin)
            return FIN_DE_ANO;
        if (diciembre.AddDays(24) >= semana && diciembre.AddDays(24) < fin)
            return NAVIDAD;
        return null;
    }
}
