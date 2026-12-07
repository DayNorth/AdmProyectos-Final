using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Aplicacion.Solicitudes;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Http;

internal static class RutasClientes
{
    internal static void Configurar(RouteGroupBuilder apiPersonal)
    {
        apiPersonal.MapGet("/customers", (IConsultasPiloto consultas, CancellationToken cancelacion) => consultas.Clientes(cancelacion));
        apiPersonal.MapGet("/customers/activity", (IConsultasPiloto consultas, TimeProvider reloj, CancellationToken cancelacion) =>
            consultas.ActividadClientes(Reglas.Hoy(reloj), cancelacion));
        apiPersonal.MapPost("/customers", (DatosCliente datos, ServicioCatalogo catalogo, CancellationToken cancelacion) =>
            catalogo.CrearCliente(datos, cancelacion));
        apiPersonal.MapGet("/customers/{id:int}", async (int id, IConsultasPiloto consultas, CancellationToken cancelacion) =>
        {
            var cliente = await consultas.Cliente(id, cancelacion) ?? throw new ExcepcionNegocio("El cliente no existe.", 404);
            var pedidos = await consultas.Pedidos(null, null, id, cancelacion);
            var totalCompras = pedidos.Where(pedido => pedido.Estado == EstadoPedido.Entregado).Sum(pedido => pedido.Total);
            return new DetalleCliente(cliente, pedidos, totalCompras);
        });
    }
}
