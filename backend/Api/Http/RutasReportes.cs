using System.Globalization;
using System.Text;
using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Http;

internal static class RutasReportes
{
    internal static void Configurar(RouteGroupBuilder apiPersonal)
    {
        apiPersonal.MapGet("/panel", (DateOnly? desde, DateOnly? hasta, ServicioReportes reportes, CancellationToken cancelacion) =>
            reportes.Panel(desde, hasta, cancelacion));
        apiPersonal.MapGet("/reportes", Reporte);
        apiPersonal.MapGet("/reportes/csv", ExportarReporte);
        apiPersonal.MapGet("/reportes/operacion", (DateOnly? desde, DateOnly? hasta, ServicioReportes reportes, CancellationToken cancelacion) =>
            reportes.Operacion(desde, hasta, cancelacion));
        apiPersonal.MapGet("/pronosticos", (int? dias, DateOnly? inicio, ServicioReportes reportes, CancellationToken cancelacion) =>
            reportes.ConsultarPronostico(dias ?? 7, cancelacion, inicio));
        apiPersonal.MapPost("/pronosticos/cobertura", async (DatosCobertura datos, ServicioReportes reportes, CancellationToken cancelacion) =>
        {
            await reportes.RegistrarSemana(datos.Semana, datos.Evento, cancelacion);
            return Results.NoContent();
        });
    }

    private static async Task<object> Reporte(DateOnly? desde, DateOnly? hasta, ServicioReportes reportes, CancellationToken cancelacion)
    {
        var resultado = await reportes.Reporte(desde, hasta, cancelacion);
        return new { resultado.Periodo.Desde, resultado.Periodo.Hasta, resultado.Resumen };
    }

    private static async Task<IResult> ExportarReporte(DateOnly? desde, DateOnly? hasta, ServicioReportes reportes, CancellationToken cancelacion)
    {
        var resultado = await reportes.Reporte(desde, hasta, cancelacion);
        var periodo = resultado.Periodo;
        var contenidoCsv = new StringBuilder("\uFEFFPedido,Fecha,Categoría,Producto,Cantidad,Precio unitario,Importe\r\n");
        foreach (var pedido in resultado.Pedidos.Where(pedido => pedido.Estado == EstadoPedido.Entregado))
        foreach (var linea in pedido.Lineas)
        {
            contenidoCsv.Append(CultureInfo.InvariantCulture,
                $"{pedido.Id},{pedido.FechaPedido:yyyy-MM-dd},{CeldaCsv(linea.Producto.Categoria)},{CeldaCsv(linea.Producto.Nombre)},{linea.Cantidad},{linea.PrecioUnitario:F2},{linea.PrecioUnitario * linea.Cantidad:F2}\r\n");
        }
        return Results.File(Encoding.UTF8.GetBytes(contenidoCsv.ToString()), "text/csv; charset=utf-8",
            $"ventas-{periodo.Desde:yyyy-MM-dd}-{periodo.Hasta:yyyy-MM-dd}.csv");
    }

    private static string CeldaCsv(string valor)
    {
        if (valor.Length > 0 && "=+-@".Contains(valor[0]))
            valor = "'" + valor;
        return "\"" + valor.Replace("\"", "\"\"") + "\"";
    }
}
