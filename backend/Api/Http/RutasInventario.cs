using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Aplicacion.Solicitudes;

namespace PetaloVerde.Api.Http;

internal static class RutasInventario
{
    internal static void Configurar(RouteGroupBuilder apiPersonal)
    {
        apiPersonal.MapGet("/inventario", (IConsultasPiloto consultas, CancellationToken cancelacion) => consultas.Inventario(cancelacion));
        apiPersonal.MapGet("/productos/{id:int}/proveedores", (int id, IConsultasPiloto consultas, CancellationToken cancelacion) =>
            consultas.Proveedores(id, cancelacion));
        apiPersonal.MapPost("/productos", (DatosProducto datos, ServicioCatalogo catalogo, CancellationToken cancelacion) =>
            catalogo.CrearProducto(datos, cancelacion));
        apiPersonal.MapPut("/productos/{id:int}/precio", (int id, DatosPrecio datos, ServicioCatalogo catalogo, CancellationToken cancelacion) =>
            catalogo.CambiarPrecio(id, datos.Precio, cancelacion));
        apiPersonal.MapPut("/productos/{id:int}/costo", (int id, DatosCosto datos, ServicioCatalogo catalogo, CancellationToken cancelacion) =>
            catalogo.CambiarCosto(id, datos.CostoUnitario, cancelacion));
        apiPersonal.MapPost("/productos/{id:int}/lotes", (int id, DatosLote datos, ServicioCatalogo catalogo, CancellationToken cancelacion) =>
            catalogo.RecibirLote(id, datos, cancelacion));
        apiPersonal.MapPost("/lotes/{id:int}/mermas", (int id, DatosMerma datos, ServicioCatalogo catalogo, CancellationToken cancelacion) =>
            catalogo.RegistrarMerma(id, datos, cancelacion));
    }
}
