using PetaloVerde.Api.Persistencia;
using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Dominio;

internal static class VerificarInventarioDemostracion
{
    internal static void Ejecutar()
    {
        var hoy = new DateOnly(2026, 12, 6);
        var inicio = Reglas.Lunes(hoy.AddMonths(-2));
        var cliente = new Cliente { Id = 1, Nombre = "Prueba", Correo = "prueba@example.test", Telefono = "", Direccion = "" };
        var productos = InventarioDemostracion.CrearCatalogo(inicio, hoy);
        for (var indice = 0; indice < productos.Length; indice++)
            productos[indice].Id = indice + 1;

        var lotes = productos.SelectMany(producto => InventarioDemostracion.CrearLotes(producto, hoy)).ToArray();
        if (lotes.Any(entrada => entrada.Lote.Cantidad < 0 || entrada.Lote.FechaIngreso > hoy
            || (entrada.Merma > 0 && (entrada.Motivo is null || entrada.Lote.FechaIngreso.AddDays(2) > hoy))))
            throw new InvalidOperationException("Las entradas y mermas deben respetar los saldos y las fechas de corte.");

        var rosas = productos.Single(producto => producto.Nombre == "Rosas rojas");
        var lotesRosas = lotes.Where(entrada => entrada.Lote.ProductoId == rosas.Id)
            .Select(entrada => entrada.Lote).OrderBy(lote => lote.FechaIngreso).ToArray();
        lotesRosas[0].Id = 10;
        var retiro = InventarioDemostracion.CrearRetiro(hoy, cliente, rosas, lotesRosas[0]);
        if (retiro.Entrega is not null || retiro.Estado != EstadoPedido.ListoParaEntrega || retiro.Total != 10500
            || retiro.Lineas.Single().Asignaciones.Single().LoteId != 10 || lotesRosas.Sum(lote => lote.Cantidad) != 48)
            throw new InvalidOperationException("El retiro debe descontar seis tallos del lote más antiguo y conservar la asignación.");

        var estados = productos.Select(producto => new ExistenciaProducto(producto,
            lotes.Where(entrada => entrada.Lote.ProductoId == producto.Id).Sum(entrada => entrada.Lote.Cantidad), []))
            .Select(existencia => existencia.Estado).ToHashSet();
        if (!estados.SetEquals(["Disponible", "Stock bajo", "Stock crítico"]))
            throw new InvalidOperationException("El inventario de demostración debe cubrir los tres estados de stock.");

        var semanas = Enumerable.Range(0, 6).Select(indice => inicio.AddDays(indice * 7)).ToArray();
        var historico = InventarioDemostracion.CrearHistorico(semanas, productos, [cliente]).ToArray();
        var fechasCatalogo = productos.ToDictionary(producto => producto.Id, producto => producto.DisponibleDesde);
        if (historico.Length < 4 || historico.Any(pedido => pedido.Estado != EstadoPedido.Entregado
            || pedido.Total != pedido.Lineas.Sum(linea => linea.Cantidad * linea.PrecioUnitario)
            || pedido.Lineas.Any(linea => fechasCatalogo[linea.ProductoId] > pedido.FechaPedido)))
            throw new InvalidOperationException("Las ventas del catálogo deben corresponder a productos disponibles a la fecha.");
    }
}
