using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Aplicacion.Solicitudes;

namespace PetaloVerde.Api.Http;

internal static class RutasInventario
{
    internal static void Configurar(RouteGroupBuilder apiPersonal)
    {
        apiPersonal.MapGet("/inventory", (IConsultasPiloto consultas, CancellationToken cancelacion) => consultas.Inventario(cancelacion));
        apiPersonal.MapGet("/products/{id:int}/suppliers", (int id, IConsultasPiloto consultas, CancellationToken cancelacion) =>
            consultas.Proveedores(id, cancelacion));
        apiPersonal.MapPost("/products", (DatosProducto datos, ServicioCatalogo catalogo, CancellationToken cancelacion) =>
            catalogo.CrearProducto(datos, cancelacion));
        apiPersonal.MapPut("/products/{id:int}/price", (int id, DatosPrecio datos, ServicioCatalogo catalogo, CancellationToken cancelacion) =>
            catalogo.CambiarPrecio(id, datos.Precio, cancelacion));
        apiPersonal.MapPut("/products/{id:int}/cost", (int id, DatosCosto datos, ServicioCatalogo catalogo, CancellationToken cancelacion) =>
            catalogo.CambiarCosto(id, datos.CostoUnitario, cancelacion));
        apiPersonal.MapPost("/products/{id:int}/lots", (int id, DatosLote datos, ServicioCatalogo catalogo, CancellationToken cancelacion) =>
            catalogo.RecibirLote(id, datos, cancelacion));
        apiPersonal.MapPost("/lots/{id:int}/discards", (int id, DatosMerma datos, ServicioCatalogo catalogo, CancellationToken cancelacion) =>
            catalogo.RegistrarMerma(id, datos, cancelacion));
    }
}
