using Microsoft.Extensions.Configuration;
using PetaloVerde.Api;
using PetaloVerde.Api.Persistencia;
using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Aplicacion.Solicitudes;
using PetaloVerde.Nucleo.Dominio;

internal static class VerificarRutas
{
    internal static async Task Ejecutar()
    {
        var fecha = new DateOnly(2026, 12, 7);
        var cliente = new Cliente { Id = 1, Nombre = "Ana", Correo = "ana@example.test", Telefono = "1", Direccion = "Cartago" };
        var repositorio = new RepositorioPedidosPrueba(fecha);
        var oeste = CrearPedido(cliente, fecha, -83.945);
        var este = CrearPedido(cliente, fecha, -83.895);
        var sinDatos = CrearPedido(cliente, fecha, null);
        var muyLejos = CrearPedido(cliente, fecha, -84.8);
        var iniciado = CrearPedido(cliente, fecha, -83.92);
        iniciado.Estado = EstadoPedido.EnCamino;
        iniciado.Entrega!.Estado = EstadoPedido.EnCamino;
        var pedidos = new[] { oeste, este, sinDatos, muyLejos, iniciado };
        foreach (var pedido in pedidos)
            repositorio.AgregarPedido(pedido);

        var reloj = new RelojFijo(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));
        var deposito = new DepositoReparto("Bodega de prueba", 9.864, -83.92);
        var servicio = new ServicioRutas(new ConsultasRutasPrueba(pedidos), repositorio, reloj, deposito);
        var solicitud = new SolicitudRutas(fecha, new TimeOnly(8, 0), new TimeOnly(9, 0), ["Carro", "Motocicleta"]);
        var plan = await servicio.Proponer(solicitud, CancellationToken.None);

        if (plan.Deposito != deposito.Nombre || plan.LatitudDeposito != deposito.Latitud || plan.LongitudDeposito != deposito.Longitud
            || plan.Rutas.Count != 2 || !plan.Rutas.SelectMany(ruta => ruta.Paradas).Select(parada => parada.PedidoId).ToHashSet().SetEquals([oeste.Id, este.Id])
            || !plan.SinRuta.Select(parada => parada.PedidoId).ToHashSet().SetEquals([sinDatos.Id, muyLejos.Id])
            || plan.Rutas.Any(ruta => ruta.Kilometros <= 0 || ruta.Regreso > solicitud.RegresoLimite!.Value
                || ruta.Paradas.Any(parada => parada.InicioEntrega < parada.VentanaInicio || parada.InicioEntrega.AddMinutes(10) > parada.VentanaFin)))
            throw new InvalidOperationException("La propuesta debe respetar franjas, regreso y disponibilidad de dos vehículos.");

        foreach (var parada in plan.Rutas.SelectMany(ruta => ruta.Paradas))
        {
            var entrega = pedidos.Single(pedido => pedido.Id == parada.PedidoId).Entrega!;
            if (parada.Latitud != entrega.Latitud || parada.Longitud != entrega.Longitud)
                throw new InvalidOperationException("El mapa debe representar las coordenadas guardadas en cada entrega.");
        }

        var unVehiculo = await servicio.Proponer(solicitud with { Vehiculos = ["Carro"] }, CancellationToken.None);
        if (unVehiculo.Rutas.Single().Paradas.Count != 1 || unVehiculo.SinRuta.Count != 3)
            throw new InvalidOperationException("Una sola unidad no puede cubrir ambas franjas simultáneas.");

        var regresoTemprano = await servicio.Proponer(solicitud with { RegresoLimite = new TimeOnly(8, 24) }, CancellationToken.None);
        if (regresoTemprano.Rutas.Count != 0)
            throw new InvalidOperationException("El regreso al depósito también debe caber dentro de la jornada.");

        var datos = new DatosPlanificacionEntrega(9.864, -83.92, new TimeOnly(8, 10), new TimeOnly(8, 35));
        await servicio.GuardarPlanificacion(sinDatos.Id, datos, CancellationToken.None);
        if (sinDatos.Entrega is not { } configurada || configurada.Latitud != datos.Latitud || configurada.VentanaFin != datos.VentanaFin
            || configurada.Responsable != "Despacho" || sinDatos.Estado != EstadoPedido.EnPreparacion)
            throw new InvalidOperationException("Guardar la ubicación y franja debe conservar el estado y el responsable.");

        var sinBodega = new ServicioRutas(new ConsultasRutasPrueba(pedidos), repositorio, reloj, deposito with { Longitud = null });
        await EsperarError(() => sinBodega.Proponer(solicitud, CancellationToken.None), 503);
        await EsperarError(() => servicio.GuardarPlanificacion(iniciado.Id, datos, CancellationToken.None), 409);
        await EsperarError(() => servicio.GuardarPlanificacion(oeste.Id, datos with { Latitud = double.NaN }, CancellationToken.None), 400);
        await EsperarError(() => servicio.GuardarPlanificacion(oeste.Id, datos with { VentanaFin = new TimeOnly(7, 0) }, CancellationToken.None), 400);
        await EsperarError(() => servicio.Proponer(solicitud with { Vehiculos = ["Carro", "carro"] }, CancellationToken.None), 400);

        var producto = new Producto { Id = 3, Nombre = "Eucalipto", Categoria = "Follaje", Descripcion = "", Precio = 850 };
        var demostracion = RutasDemostracion.CrearPedidos(fecha.AddDays(-1), producto, 1, [cliente]);
        for (var indice = 0; indice < demostracion.Count; indice++)
            demostracion[indice].Id = indice + 1;
        var depositoDemo = VerificarConfiguracion();
        var servicioDemo = new ServicioRutas(new ConsultasRutasPrueba(demostracion), repositorio, reloj, depositoDemo);
        var planDemo = await servicioDemo.Proponer(solicitud with { RegresoLimite = new TimeOnly(17, 0) }, CancellationToken.None);
        if (planDemo.Rutas.Count != 2 || planDemo.Rutas.Sum(ruta => ruta.Paradas.Count) != 4 || planDemo.SinRuta.Count != 0)
            throw new InvalidOperationException("Las cuatro entregas ficticias deben poder planificarse con ambos vehículos.");

        var comparativa = RutasDemostracion.CrearPedidos(fecha.AddDays(-1), producto, 1, [cliente], comparativa: true);
        for (var indice = 0; indice < comparativa.Count; indice++)
            comparativa[indice].Id = indice + 1;
        var servicioComparativa = new ServicioRutas(new ConsultasRutasPrueba(comparativa), repositorio, reloj, depositoDemo);
        var escenario = await servicioComparativa.Proponer(solicitud with
        {
            Fecha = fecha.AddDays(1), RegresoLimite = new TimeOnly(17, 0), Vehiculos = ["Carro"]
        }, CancellationToken.None);
        var normal = escenario.RutasNormales.Single();
        var optimizada = escenario.Rutas.Single();
        if (normal.Paradas.Count != 8 || optimizada.Paradas.Count != 8
            || !normal.Paradas.Select(parada => parada.PedidoId).SequenceEqual(Enumerable.Range(1, 8))
            || optimizada.MinutosViaje >= normal.MinutosViaje || optimizada.MinutosDuracion >= normal.MinutosDuracion
            || escenario.SinRutaNormal.Count != 0 || escenario.SinRuta.Count != 0)
            throw new InvalidOperationException("La demostración debe comparar las ocho entregas y reducir el tiempo estimado.");
        Console.WriteLine($"Demo comparativa: {normal.MinutosViaje} → {optimizada.MinutosViaje} min de viaje; " +
            $"{normal.MinutosDuracion} → {optimizada.MinutosDuracion} min hasta el regreso.");
    }

    private static DepositoReparto VerificarConfiguracion()
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var sinDeposito = ConfiguracionDeposito.Leer(configuracion);
        if (sinDeposito.Latitud is not null || sinDeposito.Longitud is not null)
            throw new InvalidOperationException("Fuera de la demo no se deben usar coordenadas ficticias.");

        configuracion["DemoData"] = "true";
        var demo = ConfiguracionDeposito.Leer(configuracion);
        configuracion["Deposito:Latitud"] = "9.91";
        if (ConfiguracionDeposito.Leer(configuracion).Longitud is not null)
            throw new InvalidOperationException("Una configuración parcial no debe mezclar coordenadas reales y ficticias.");

        configuracion["Deposito:Longitud"] = "-83.99";
        configuracion["Deposito:Nombre"] = " Bodega principal ";
        var personalizado = ConfiguracionDeposito.Leer(configuracion);
        if (personalizado != new DepositoReparto("Bodega principal", 9.91, -83.99)
            || demo.Latitud != 9.864 || demo.Longitud != -83.921)
            throw new InvalidOperationException("La bodega fija debe respetar la configuración y los datos de demostración.");

        return demo;
    }

    private static Pedido CrearPedido(Cliente cliente, DateOnly fecha, double? longitud) => new()
    {
        ClienteId = cliente.Id, Cliente = cliente, FechaPedido = fecha, Canal = "Local", Estado = EstadoPedido.EnPreparacion,
        Entrega = new Entrega
        {
            Direccion = cliente.Direccion, FechaProgramada = fecha, HoraProgramada = new TimeOnly(8, 10), Responsable = "Despacho",
            Latitud = longitud.HasValue ? 9.864 : null, Longitud = longitud,
            VentanaInicio = longitud.HasValue ? new TimeOnly(8, 10) : null,
            VentanaFin = longitud.HasValue ? new TimeOnly(8, 35) : null
        }
    };

    private static async Task EsperarError(Func<Task> operacion, int estado)
    {
        try { await operacion(); }
        catch (ExcepcionNegocio excepcion) when (excepcion.Estado == estado) { return; }
        throw new InvalidOperationException($"Se esperaba un error de negocio con estado {estado}.");
    }
}
