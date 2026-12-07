using System.Net.Mail;
using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Aplicacion.Solicitudes;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion;

public sealed class ServicioCatalogo(IRepositorioCatalogo repositorio, TimeProvider reloj)
{
    public Task<Cliente> CrearCliente(DatosCliente datos, CancellationToken cancelacion)
    {
        var correo = Reglas.Obligatorio(datos.Correo, 100, "Correo");
        if (!MailAddress.TryCreate(correo, out var direccion) || direccion.Address != correo)
            throw new ExcepcionNegocio("Ingresá un correo válido.");

        var cliente = new Cliente
        {
            Nombre = Reglas.Obligatorio(datos.Nombre, 100, "Nombre"), Correo = correo,
            Telefono = Reglas.Obligatorio(datos.Telefono, 20, "Teléfono"),
            Direccion = Reglas.Opcional(datos.Direccion, 200, "Dirección")
        };
        return repositorio.EjecutarEnTransaccion(() => { repositorio.AgregarCliente(cliente); return Task.FromResult(cliente); }, cancelacion);
    }

    public Task<Producto> CrearProducto(DatosProducto datos, CancellationToken cancelacion)
    {
        ValidarPrecio(datos.Precio);
        ValidarCosto(datos.CostoUnitario);
        if (datos.StockMinimo < 0)
            throw new ExcepcionNegocio("El mínimo debe ser mayor o igual a cero.");
        var producto = new Producto
        {
            Nombre = Reglas.Obligatorio(datos.Nombre, 100, "Nombre"),
            Categoria = Reglas.Obligatorio(datos.Categoria, 50, "Categoría"),
            Descripcion = Reglas.Opcional(datos.Descripcion, 250, "Descripción"),
            Precio = datos.Precio, CostoUnitario = datos.CostoUnitario,
            StockMinimo = datos.StockMinimo, DisponibleDesde = Reglas.Hoy(reloj)
        };
        return repositorio.EjecutarEnTransaccion(() => { repositorio.AgregarProducto(producto); return Task.FromResult(producto); }, cancelacion);
    }

    public Task<Producto> CambiarPrecio(int productoId, decimal precio, CancellationToken cancelacion)
    {
        ValidarPrecio(precio);
        return repositorio.EjecutarEnTransaccion(async () =>
        {
            var producto = (await repositorio.BuscarProductos([productoId], cancelacion)).SingleOrDefault()
                ?? throw new ExcepcionNegocio("El producto no existe.", 404);
            producto.Precio = precio;
            return producto;
        }, cancelacion);
    }

    public Task<Producto> CambiarCosto(int productoId, decimal costoUnitario, CancellationToken cancelacion)
    {
        ValidarCosto(costoUnitario);
        return repositorio.EjecutarEnTransaccion(async () =>
        {
            var producto = (await repositorio.BuscarProductos([productoId], cancelacion)).SingleOrDefault()
                ?? throw new ExcepcionNegocio("El producto no existe.", 404);
            producto.CostoUnitario = costoUnitario;
            producto.CostoSimulado = false;
            return producto;
        }, cancelacion);
    }

    public Task<Lote> RecibirLote(int productoId, DatosLote datos, CancellationToken cancelacion)
    {
        if (datos.Cantidad <= 0 || datos.FechaIngreso == default || datos.FechaIngreso > Reglas.Hoy(reloj))
            throw new ExcepcionNegocio("Ingresá una cantidad positiva y una fecha de ingreso válida.");

        return repositorio.EjecutarEnTransaccion(async () =>
        {
            if ((await repositorio.BuscarProductos([productoId], cancelacion)).Count == 0)
                throw new ExcepcionNegocio("El producto no existe.", 404);
            var lote = new Lote { ProductoId = productoId, Cantidad = datos.Cantidad, FechaIngreso = datos.FechaIngreso };
            repositorio.AgregarLote(lote);
            return lote;
        }, cancelacion);
    }

    public Task<Merma> RegistrarMerma(int loteId, DatosMerma datos, CancellationToken cancelacion) =>
        repositorio.EjecutarEnTransaccion(async () =>
        {
            var lote = (await repositorio.BuscarLotes([loteId], cancelacion)).SingleOrDefault()
                ?? throw new ExcepcionNegocio("El lote no existe.", 404);
            if (datos.Cantidad <= 0 || datos.Cantidad > lote.Cantidad)
                throw new ExcepcionNegocio("La cantidad debe estar entre 1 y el saldo del lote.");
            var merma = new Merma
            {
                LoteId = loteId, Cantidad = datos.Cantidad, FechaRegistro = Reglas.Hoy(reloj),
                Motivo = Reglas.Obligatorio(datos.Motivo, 200, "Motivo")
            };
            lote.Cantidad -= merma.Cantidad;
            repositorio.AgregarMerma(merma);
            return merma;
        }, cancelacion);

    private static void ValidarPrecio(decimal precio)
    {
        if (precio < 0 || precio > 99999999.99m || decimal.Round(precio, 2) != precio)
            throw new ExcepcionNegocio("Ingresá un precio válido con hasta dos decimales.");
    }

    private static void ValidarCosto(decimal? costoUnitario)
    {
        if (costoUnitario is decimal costo && (costo < 0 || costo > 99999999.99m || decimal.Round(costo, 2) != costo))
            throw new ExcepcionNegocio("Ingresá un costo unitario válido con hasta dos decimales.");
    }
}
