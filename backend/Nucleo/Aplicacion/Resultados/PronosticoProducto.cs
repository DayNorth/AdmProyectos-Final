using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record PronosticoProducto(int ProductoId, string Producto, long Disponible, decimal? Estimacion,
    long? Reposicion, IReadOnlyList<PuntoDemanda> Historial, IReadOnlyList<Pronostico> Proyecciones,
    int SemanasEvaluadas, decimal? ErrorAbsolutoMedio, decimal? ErrorUltimaSemana, decimal? ValorEstimado);
