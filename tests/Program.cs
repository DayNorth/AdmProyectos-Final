using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Aplicacion.Solicitudes;
using PetaloVerde.Nucleo.Dominio;

var hoy = new DateOnly(2026, 12, 6);
var reloj = new RelojFijo(new DateTimeOffset(2026, 12, 6, 18, 0, 0, TimeSpan.Zero));
var repositorio = new RepositorioPedidosPrueba(hoy);
var servicio = new ServicioPedidos(repositorio, reloj);
var cancelacion = CancellationToken.None;
var peonias = repositorio.Productos[0];
peonias.CostoUnitario = 1120;
peonias.CostoSimulado = true;
var solicitud = new SolicitudPedido(Guid.NewGuid(), 1, "WhatsApp", [new ArticuloPedido(1, 2)],
    new DatosEntrega("San José", hoy, Latitud: 9.93, Longitud: -84.08,
        VentanaInicio: new TimeOnly(13, 30), VentanaFin: new TimeOnly(14, 0)));

var servicioFormularioAnterior = new ServicioPedidos(new RepositorioPedidosPrueba(hoy), reloj);
var pedidoFormularioAnterior = await servicioFormularioAnterior.Confirmar(solicitud with
{
    Entrega = new DatosEntrega("San José", hoy, HoraProgramada: new TimeOnly(11, 30))
}, cancelacion);
Comprobar(pedidoFormularioAnterior.Entrega is
    { Franja: "mediodia", Latitud: null, Longitud: null, VentanaInicio: null, VentanaFin: null }
    && pedidoFormularioAnterior.Entrega.HoraProgramada == new TimeOnly(11, 30), "Alta anterior con franja inferida y destino por completar");
await EsperarError(() => servicioFormularioAnterior.Confirmar(solicitud with
{
    ClaveConfirmacion = Guid.NewGuid(),
    Entrega = new DatosEntrega("San José", hoy, HoraProgramada: new TimeOnly(17, 0))
}, cancelacion), 400);
// A las 12:00 la franja de la mañana ya cerró: hoy se rechaza y mañana se acepta.
await EsperarError(() => servicioFormularioAnterior.Confirmar(solicitud with
{
    ClaveConfirmacion = Guid.NewGuid(),
    Entrega = new DatosEntrega("San José", hoy, Franja: "manana", Latitud: 9.93, Longitud: -84.08)
}, cancelacion), 400);
Comprobar((await servicioFormularioAnterior.Confirmar(solicitud with
{
    ClaveConfirmacion = Guid.NewGuid(),
    Entrega = new DatosEntrega("San José", hoy.AddDays(1), Franja: "manana", Latitud: 9.93, Longitud: -84.08)
}, cancelacion)).Entrega?.Franja == "manana", "Franja cerrada hoy se acepta para mañana");
// Capacidad: con la franja de la tarde (2h45) y un traslado largo, el horario se llena y la siguiente entrega se rechaza.
var deposito = new DepositoReparto("Bodega", 9.864, -83.921);
var repositorioCapacidad = new RepositorioPedidosPrueba(hoy);
repositorioCapacidad.Lotes[0].Cantidad = 1000;
var servicioCapacidad = new ServicioPedidos(repositorioCapacidad, reloj, deposito);
var capacidad = 0;
try
{
    for (; capacidad < 40; capacidad++)
        await servicioCapacidad.Confirmar(solicitud with
        {
            ClaveConfirmacion = Guid.NewGuid(), Elementos = [new ArticuloPedido(1, 1)],
            Entrega = new DatosEntrega("Lejos", hoy.AddDays(1), Franja: "tarde", Latitud: 9.75, Longitud: -83.80)
        }, cancelacion);
}
catch (ExcepcionNegocio fallo) when (fallo.Estado == 409 && fallo.Message.Contains("capacidad")) { }
Comprobar(capacidad is > 0 and < 40, "La franja rechaza entregas cuando el traslado y las paradas llenan el horario");
// Mover una entrega a la franja llena también se rechaza.
var cercana = await servicioCapacidad.Confirmar(solicitud with
{
    ClaveConfirmacion = Guid.NewGuid(), Elementos = [new ArticuloPedido(2, 1)],
    Entrega = new DatosEntrega("Cerca", hoy.AddDays(1), Franja: "manana", Latitud: 9.75, Longitud: -83.80)
}, cancelacion);
var servicioRutasCapacidad = new ServicioRutas(new ConsultasRutasPrueba([]), repositorioCapacidad, reloj, deposito);
await EsperarError(() => servicioRutasCapacidad.GuardarPlanificacion(cercana.Id,
    new DatosPlanificacionEntrega(9.75, -83.80, null, null, "tarde"), cancelacion), 409);
var disponibilidad = (await servicioRutasCapacidad.Disponibilidad(hoy.AddDays(1), cancelacion)).ToDictionary(franja => franja.Codigo, franja => franja.Llena);
Comprobar(disponibilidad["tarde"] && !disponibilidad["manana"], "La disponibilidad marca llena solo la franja sin cupo");
Comprobar((await servicioRutasCapacidad.Disponibilidad(hoy, cancelacion)).Single(franja => franja.Codigo == "manana").Llena, "Una franja cerrada figura como no disponible");

foreach (var datosInvalidos in new[]
{
    solicitud.Entrega! with { Latitud = null },
    solicitud.Entrega! with { VentanaFin = new TimeOnly(13, 35) }
})
{
    await EsperarError(() => servicio.Confirmar(solicitud with { Entrega = datosInvalidos }, cancelacion), 400);
}

var pedido = await servicio.Confirmar(solicitud, cancelacion);
Comprobar(pedido.Total == 4000 && repositorio.Lotes[0].Cantidad == 3 && repositorio.Lotes[1].Cantidad == 6, "Consumo FIFO y precio");
Comprobar(pedido.Entrega is { Latitud: 9.93, Longitud: -84.08, Responsable: Entrega.SIN_ASIGNAR }
    && pedido.Entrega.HoraProgramada == new TimeOnly(13, 30) && pedido.Entrega.VentanaFin == new TimeOnly(14, 0), "Planificación guardada al confirmar");
Comprobar(new ExistenciaProducto(peonias, 9, repositorio.Lotes).Estado == "Stock bajo", "Alerta sobre la suma");
Comprobar(new ExistenciaProducto(peonias, 10, repositorio.Lotes).Estado == "Disponible", "Saldo igual al mínimo");

peonias.Precio = 2500;
peonias.CostoUnitario = 1400;
peonias.CostoSimulado = false;
repositorio.Productos[1].CostoUnitario = 1800;
var repetido = await servicio.Confirmar(solicitud, cancelacion);
Comprobar(ReferenceEquals(pedido, repetido) && pedido.Lineas[0].PrecioUnitario == 2000 && repositorio.Lotes[0].Cantidad == 3, "Confirmación idempotente");
Comprobar(repetido.Lineas[0].CostoUnitario == 1120 && repetido.Lineas[0].CostoSimulado, "Costo histórico conservado tras cambiar el catálogo");
await servicio.CambiarEstado(pedido.Id, AccionPedido.Preparar, cancelacion);
await EsperarError(() => servicio.CambiarEstado(pedido.Id, AccionPedido.Iniciar, cancelacion), 409);
await servicio.CambiarEstado(pedido.Id, AccionPedido.MarcarListo, cancelacion);
Comprobar(pedido.Estado == EstadoPedido.ListoParaEntrega, "Pedido listo para entrega antes de despachar");
await EsperarError(() => servicio.CambiarEstado(pedido.Id, AccionPedido.Iniciar, cancelacion), 400);
await servicio.CambiarEstado(pedido.Id, AccionPedido.Iniciar, cancelacion, "Reparto");
Comprobar(pedido.Entrega?.Responsable == "Reparto" && pedido.Entrega.Estado == EstadoPedido.EnCamino, "Asignación al despachar");
await servicio.CambiarEstado(pedido.Id, AccionPedido.Completar, cancelacion);
await servicio.CambiarEstado(pedido.Id, AccionPedido.Completar, cancelacion);
Comprobar(pedido.Estado == EstadoPedido.Entregado && pedido.Entrega?.Estado == EstadoPedido.Entregado, "Entrega idempotente");

var segundo = await servicio.Confirmar(solicitud with
{
    ClaveConfirmacion = Guid.NewGuid(), Elementos = [new ArticuloPedido(1, 1), new ArticuloPedido(2, 1)], Entrega = null
}, cancelacion);
Comprobar(segundo.Entrega is null && segundo.Lineas.Count == 2, "Retiro local y pedido de varias líneas");
await servicio.CambiarEstado(segundo.Id, AccionPedido.Preparar, cancelacion);
await EsperarError(() => servicio.CambiarEstado(segundo.Id, AccionPedido.Completar, cancelacion), 409);
await servicio.CambiarEstado(segundo.Id, AccionPedido.MarcarListo, cancelacion);
await servicio.CambiarEstado(segundo.Id, AccionPedido.Completar, cancelacion);
var resumen = Analisis.ResumirVentas([pedido, segundo], hoy, hoy);
Comprobar(resumen.Ventas == 10000 && resumen.TicketPromedio == 5000 && resumen.PorCategoria.Sum(categoria => categoria.Ventas) == 10000, "Conciliación");
Comprobar(resumen.CostoVentas == 5440 && resumen.MargenBruto == 4560 && resumen.PorcentajeMargenBruto == 45.6m
    && resumen.IncluyeCostosSimulados && resumen.LineasSinCosto == 0, "Margen bruto con costos de cada línea");
segundo.Lineas[1].CostoUnitario = null;
var sinCosto = Analisis.ResumirVentas([pedido, segundo], hoy, hoy);
Comprobar(sinCosto.Ventas == 10000 && sinCosto.MargenBruto is null && sinCosto.LineasSinCosto == 1, "Margen indeterminado con cobertura incompleta");

var cancelado = await servicio.Confirmar(solicitud with { ClaveConfirmacion = Guid.NewGuid() }, cancelacion);
await servicio.CambiarEstado(cancelado.Id, AccionPedido.Cancelar, cancelacion);
await servicio.CambiarEstado(cancelado.Id, AccionPedido.Cancelar, cancelacion);
Comprobar(cancelado.Entrega is null && repositorio.Lotes[0].Cantidad == 2 && repositorio.Lotes[1].Cantidad == 6, "Reversión de lotes una sola vez");
var vacio = Analisis.ResumirVentas([cancelado], hoy, hoy);
Comprobar(vacio.Ventas == 0 && vacio.TicketPromedio is null && vacio.MargenBruto is null, "Período sin ventas");

var corte = Reglas.Lunes(hoy);
var cobertura = Enumerable.Range(1, 5).Select(indice => new SemanaObservada
{
    Semana = corte.AddDays(-indice * 7), Origen = "Histórico ficticio"
}).ToArray();
var historial = cobertura.Select(semana => new VentaProductoDia(semana.Semana, peonias.Id, 12)).ToArray();
var inventario = new[] { new ExistenciaProducto(peonias, 9, repositorio.Lotes) };
var pronostico = Analisis.EstimarDemanda(hoy, 7, inventario, cobertura, historial).Single();
Comprobar(pronostico.Estimacion == 12 && pronostico.Reposicion == 3 && pronostico.ErrorAbsolutoMedio == 0 && pronostico.Proyecciones.Count == 2,
    "Pronóstico, cobertura y prorrateo");
Comprobar(Analisis.EstimarDemanda(hoy, 7, inventario, cobertura.Skip(1).ToArray(), historial).Single().Estimacion is null,
    "Historial insuficiente si falta la última semana");

VerificarContrato.Ejecutar();
VerificarDemandaEstacional.Ejecutar();
VerificarEntregasDemostracion.Ejecutar();
VerificarReportesDemostracion.Ejecutar();
VerificarInventarioDemostracion.Ejecutar();
await VerificarRutas.Ejecutar();
Console.WriteLine("Validaciones del dominio, del contrato HTTP y de los datos de demostración correctas.");

static void Comprobar(bool condicion, string descripcion)
{
    if (!condicion)
        throw new InvalidOperationException(descripcion);
}

static async Task EsperarError(Func<Task> operacion, int codigo)
{
    try { await operacion(); }
    catch (ExcepcionNegocio error) when (error.Estado == codigo) { return; }
    throw new InvalidOperationException($"Se esperaba el código de negocio {codigo}.");
}
