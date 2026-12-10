using System.Text.Json;
using PetaloVerde.Api.Http;
using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Aplicacion.Solicitudes;
using PetaloVerde.Nucleo.Dominio;

internal static class VerificarContrato
{
    internal static void Ejecutar()
    {
        var opciones = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        ContratoHttp.Configurar(opciones);
        const string SOLICITUD = """
            {"claveConfirmacion":"18031448-cc4d-4caa-8e3c-aa96cf344d09","clienteId":1,"canal":"Local",
             "elementos":[{"productoId":2,"cantidad":3}],
             "entrega":{"direccion":"San José","fechaProgramada":"2026-12-06",                         "latitud":9.93,"longitud":-84.08,"ventanaInicio":"12:30:00","ventanaFin":"13:30:00"}}
            """;
        var pedido = JsonSerializer.Deserialize<SolicitudPedido>(SOLICITUD, opciones);
        if (pedido?.ClienteId != 1 || pedido.Elementos?[0]?.Cantidad != 3
            || pedido.Entrega is not { Latitud: 9.93, Longitud: -84.08 }
            || pedido.Entrega.VentanaInicio != new TimeOnly(12, 30) || pedido.Entrega.VentanaFin != new TimeOnly(13, 30))
            throw new InvalidOperationException("El contrato de confirmación no es compatible.");
        var entregaConHora = JsonSerializer.Deserialize<DatosEntrega>(
            """{"direccion":"San José","fechaProgramada":"2026-12-06","horaProgramada":"11:30:00"}""", opciones);
        if (entregaConHora?.HoraProgramada != new TimeOnly(11, 30))
            throw new InvalidOperationException("El horario programado debe poder leerse.");

        var jsonEstado = JsonSerializer.Serialize(new ConteoEstado(EstadoPedido.EnCamino, 3), opciones);
        if (jsonEstado != """{"estado":"EnCamino","cantidadPedidos":3}"""
            || JsonSerializer.Deserialize<DatosEstado>("""{"accion":"Completar"}""", opciones)?.Accion != AccionPedido.Completar)
            throw new InvalidOperationException("Los estados del contrato HTTP cambiaron.");

        var cliente = new Cliente { Nombre = "Ana", Correo = "ana@example.test", Telefono = "1", Direccion = "San José" };
        var jsonCliente = JsonSerializer.Serialize(new DetalleCliente(cliente, [], 0), opciones);
        using var documento = JsonDocument.Parse(jsonCliente);
        if (documento.RootElement.GetProperty("cliente").GetProperty("nombre").GetString() != "Ana"
            || documento.RootElement.GetProperty("cliente").GetProperty("correo").GetString() != "ana@example.test"
            || documento.RootElement.GetProperty("pedidos").GetArrayLength() != 0
            || documento.RootElement.GetProperty("totalCompras").GetDecimal() != 0)
            throw new InvalidOperationException("El contrato de clientes no es compatible.");
    }
}
