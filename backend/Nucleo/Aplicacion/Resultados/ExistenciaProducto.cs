using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record ExistenciaProducto(Producto Producto, long Disponible, IReadOnlyList<Lote> Lotes)
{
    public string Estado => Disponible >= Producto.StockMinimo ? "Disponible"
        : Disponible * 4 <= Producto.StockMinimo ? "Stock crítico" : "Stock bajo";
}
