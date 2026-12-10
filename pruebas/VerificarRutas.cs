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
        var express = CrearPedido(cliente, fecha, -83.92);
        express.Entrega!.Franja = FranjaReparto.EXPRESS;
        var pedidos = new[] { oeste, este, sinDatos, muyLejos, iniciado, express };
        foreach (var pedido in pedidos)
            repositorio.AgregarPedido(pedido);

        var reloj = new RelojFijo(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));
        var deposito = new DepositoReparto("Bodega de prueba", 9.864, -83.92);
        var servicio = new ServicioRutas(new ConsultasRutasPrueba(pedidos), repositorio, reloj, deposito);
        var solicitud = new SolicitudRutas(fecha, "manana", ["Carro", "Motocicleta"]);
        var manana = FranjaReparto.Buscar("manana");
        var plan = await servicio.Proponer(solicitud, CancellationToken.None);

        if (plan.Deposito != deposito.Nombre || plan.LatitudDeposito != deposito.Latitud || plan.LongitudDeposito != deposito.Longitud
            || plan.Rutas.Count != 2 || !plan.Rutas.SelectMany(ruta => ruta.Paradas).Select(parada => parada.PedidoId).ToHashSet().SetEquals([oeste.Id, este.Id])
            || !plan.SinRuta.Select(parada => parada.PedidoId).ToHashSet().SetEquals([sinDatos.Id, muyLejos.Id])
            || plan.Rutas.Any(ruta => ruta.Kilometros <= 0 || ruta.Regreso > manana.Fin || ruta.Salida != manana.Inicio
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

        var datos = new DatosPlanificacionEntrega(9.864, -83.92, new TimeOnly(8, 40), new TimeOnly(9, 5));
        await servicio.GuardarPlanificacion(sinDatos.Id, datos, CancellationToken.None);
        if (sinDatos.Entrega is not { } configurada || configurada.Latitud != datos.Latitud || configurada.VentanaFin != datos.VentanaFin
            || configurada.Responsable != Entrega.SIN_ASIGNAR || sinDatos.Estado != EstadoPedido.ListoParaEntrega)
            throw new InvalidOperationException("Guardar la ubicación y franja debe conservar el estado y dejar la asignación al sistema.");

        var sinBodega = new ServicioRutas(new ConsultasRutasPrueba(pedidos), repositorio, reloj, deposito with { Longitud = null });
        await EsperarError(() => sinBodega.Proponer(solicitud, CancellationToken.None), 503);
        await EsperarError(() => servicio.GuardarPlanificacion(iniciado.Id, datos, CancellationToken.None), 409);
        await EsperarError(() => servicio.GuardarPlanificacion(oeste.Id, datos with { Latitud = double.NaN }, CancellationToken.None), 400);
        await EsperarError(() => servicio.GuardarPlanificacion(oeste.Id, datos with { VentanaFin = new TimeOnly(7, 0) }, CancellationToken.None), 400);
        await EsperarError(() => servicio.Proponer(solicitud with { Vehiculos = ["Carro", "carro"] }, CancellationToken.None), 400);
        await EsperarError(() => servicio.Proponer(solicitud with { Franja = "express" }, CancellationToken.None), 400);

        var producto = new Producto { Id = 3, Nombre = "Eucalipto", Categoria = "Follaje", Descripcion = "", Precio = 850 };
        var depositoDemo = VerificarConfiguracion();
        var agenda = RutasDemostracion.CrearAgenda(fecha, producto, [cliente]);
        var repetida = RutasDemostracion.CrearAgenda(fecha, producto, [cliente]);
        var planificables = agenda.Where(pedido => pedido.Entrega!.Estado == EstadoPedido.Pendiente).ToArray();
        if (agenda.Length != 93 || agenda.Select(pedido => pedido.ClaveConfirmacion).Distinct().Count() != 93
            || !agenda.Select(pedido => pedido.ClaveConfirmacion).SequenceEqual(repetida.Select(pedido => pedido.ClaveConfirmacion))
            || !planificables.GroupBy(pedido => pedido.Entrega!.FechaProgramada).OrderBy(grupo => grupo.Key)
                .Select(grupo => (grupo.Key, grupo.Count())).SequenceEqual(Enumerable.Range(0, 7).Select(dia => (fecha.AddDays(dia), 13)))
            || !agenda.Where(pedido => pedido.Entrega!.Estado != EstadoPedido.Pendiente)
                .Select(pedido => (pedido.Entrega!.FechaProgramada, pedido.Entrega.Estado))
                .SequenceEqual([(fecha, EstadoPedido.EnCamino), (fecha, EstadoPedido.Entregado)]))
            throw new InvalidOperationException("La agenda debe cubrir siete días, conservar las claves y mostrar seguimiento hoy.");

        if (planificables.Any(pedido => pedido.Entrega!.Franja is null
                || pedido.Entrega.HoraProgramada < pedido.Entrega.VentanaInicio || pedido.Entrega.HoraProgramada >= pedido.Entrega.VentanaFin
                || pedido.Entrega.VentanaInicio < FranjaReparto.REGULARES[0].Inicio || pedido.Entrega.VentanaFin > FranjaReparto.REGULARES[^1].Fin))
            throw new InvalidOperationException("Las entregas de demostración deben quedar dentro de su franja.");

        // A las 15:45 caben 3 de 4 paradas; la inserción golosa las repartía en 32,04 km y el mejor reparto mide 27,62 km.
        var tres = new[] { (9.875, -83.946), (9.842, -83.881), (9.838, -83.956) }.Select((punto, indice) =>
        {
            var pedido = CrearPedido(cliente, fecha, punto.Item2);
            pedido.Id = 900 + indice;
            pedido.Entrega!.Latitud = punto.Item1;
            pedido.Entrega.HoraProgramada = new TimeOnly(14, 15).AddMinutes(indice * 15);
            pedido.Entrega.VentanaInicio = new TimeOnly(14, 15);
            pedido.Entrega.VentanaFin = new TimeOnly(17, 0);
            pedido.Entrega.Franja = "tarde";
            return pedido;
        }).ToArray();
        var cuatro = tres.Append(CrearPedido(cliente, fecha, -83.861)).ToArray();
        cuatro[3].Id = 903;
        cuatro[3].Entrega!.Latitud = 9.861;
        cuatro[3].Entrega.HoraProgramada = new TimeOnly(15, 0);
        cuatro[3].Entrega.VentanaInicio = new TimeOnly(14, 15);
        cuatro[3].Entrega.VentanaFin = new TimeOnly(17, 0);
        cuatro[3].Entrega.Franja = "tarde";
        var relojTarde = new RelojFijo(new DateTimeOffset(2026, 12, 7, 15, 45, 0, TimeSpan.FromHours(-6)));
        var servicioTres = new ServicioRutas(new ConsultasRutasPrueba(cuatro), repositorio, relojTarde, new DepositoReparto("Bodega", 9.864, -83.921));
        var refinado = await servicioTres.Proponer(new SolicitudRutas(fecha, "tarde", ["Carro", "Motocicleta"]), CancellationToken.None);
        if (refinado.Rutas.Sum(ruta => ruta.Paradas.Count) != 3 || refinado.Rutas.Sum(ruta => ruta.Kilometros) > 27.7)
            throw new InvalidOperationException("La ruta optimizada debe encontrar el mejor reparto entre vehículos.");

        var comparativa = planificables.Where(pedido => pedido.Entrega!.FechaProgramada == fecha).ToArray();
        for (var indice = 0; indice < comparativa.Length; indice++)
            comparativa[indice].Id = indice + 1;
        var servicioComparativa = new ServicioRutas(new ConsultasRutasPrueba(comparativa), repositorio, reloj, depositoDemo);
        foreach (var franja in FranjaReparto.REGULARES)
        {
            var escenario = await servicioComparativa.Proponer(solicitud with
            {
                Franja = franja.Codigo, Vehiculos = ["Carro"]
            }, CancellationToken.None);
            var normal = escenario.RutasNormales.Single();
            var optimizada = escenario.Rutas.Single();
            if (normal.Paradas.Count != 4 || optimizada.Paradas.Count != 4
                || optimizada.MinutosViaje >= normal.MinutosViaje || optimizada.Regreso > franja.Fin || optimizada.Salida != franja.Inicio
                || escenario.SinRutaNormal.Count != 0 || escenario.SinRuta.Count != 0)
                throw new InvalidOperationException($"La demo debe optimizar la franja {franja.Nombre} y regresar antes de su cierre.");
            Console.WriteLine($"{franja.Nombre}: {normal.MinutosViaje} → {optimizada.MinutosViaje} min de viaje.");
        }

        var relojDespacho = new RelojFijo(new DateTimeOffset(2026, 12, 7, 15, 0, 0, TimeSpan.Zero));
        var pedidosServicio = new ServicioPedidos(repositorio, relojDespacho);
        var rutasHoy = new ServicioRutas(new ConsultasRutasPrueba(pedidos), repositorio, relojDespacho, deposito);
        var relojFueraDeFranja = new RelojFijo(new DateTimeOffset(2026, 12, 7, 17, 30, 0, TimeSpan.Zero));
        var servicioFueraDeFranja = new ServicioRutas(new ConsultasRutasPrueba(pedidos), repositorio, relojFueraDeFranja, deposito);
        await EsperarError(() => servicioFueraDeFranja.Proponer(solicitud, CancellationToken.None), 400);
        await pedidosServicio.CambiarEstado(express.Id, AccionPedido.Iniciar, CancellationToken.None);
        var segundoExpress = CrearPedido(cliente, fecha, -83.92);
        var tercerExpress = CrearPedido(cliente, fecha, -83.92);
        foreach (var pedido in new[] { segundoExpress, tercerExpress })
        {
            pedido.Entrega!.Franja = FranjaReparto.EXPRESS;
            repositorio.AgregarPedido(pedido);
        }
        await pedidosServicio.CambiarEstado(segundoExpress.Id, AccionPedido.Iniciar, CancellationToken.None);
        if (express.Entrega.VehiculoExpress != "Motocicleta" || segundoExpress.Entrega!.VehiculoExpress != "Carro")
            throw new InvalidOperationException("El sistema debe asignar primero la motocicleta y después el carro.");
        await EsperarError(() => pedidosServicio.CambiarEstado(tercerExpress.Id, AccionPedido.Iniciar, CancellationToken.None), 409);
        await pedidosServicio.CambiarEstado(segundoExpress.Id, AccionPedido.Completar, CancellationToken.None);
        await pedidosServicio.CambiarEstado(segundoExpress.Id, AccionPedido.RegistrarRegreso, CancellationToken.None);
        await pedidosServicio.CambiarEstado(express.Id, AccionPedido.Completar, CancellationToken.None);
        var ocupado = await rutasHoy.Proponer(solicitud, CancellationToken.None);
        if (!ocupado.VehiculosOcupados.SequenceEqual(["Motocicleta"]) || ocupado.Rutas.Any(ruta => ruta.Vehiculo == "Motocicleta"))
            throw new InvalidOperationException("El vehículo Express sigue ocupado después de entregar.");
        await pedidosServicio.CambiarEstado(express.Id, AccionPedido.RegistrarRegreso, CancellationToken.None);
        if ((await rutasHoy.Proponer(solicitud, CancellationToken.None)).VehiculosOcupados.Count != 0)
            throw new InvalidOperationException("El regreso a bodega debe liberar el vehículo.");
    }

    private static DepositoReparto VerificarConfiguracion()
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var sinDeposito = ConfiguracionDeposito.Leer(configuracion);
        if (sinDeposito.Latitud is not null || sinDeposito.Longitud is not null)
            throw new InvalidOperationException("Fuera de la demo no se deben usar coordenadas ficticias.");

        configuracion["DatosDemostracion"] = "true";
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
        ClienteId = cliente.Id, Cliente = cliente, FechaPedido = fecha, Canal = "Local", Estado = EstadoPedido.ListoParaEntrega,
        Entrega = new Entrega
        {
            Direccion = cliente.Direccion, FechaProgramada = fecha, HoraProgramada = new TimeOnly(8, 40), Responsable = "Despacho",
            Latitud = longitud.HasValue ? 9.864 : null, Longitud = longitud,
            VentanaInicio = longitud.HasValue ? new TimeOnly(8, 40) : null,
            VentanaFin = longitud.HasValue ? new TimeOnly(9, 5) : null,
            Franja = "manana"
        }
    };

    private static async Task EsperarError(Func<Task> operacion, int estado)
    {
        try { await operacion(); }
        catch (ExcepcionNegocio excepcion) when (excepcion.Estado == estado) { return; }
        throw new InvalidOperationException($"Se esperaba un error de negocio con estado {estado}.");
    }
}
