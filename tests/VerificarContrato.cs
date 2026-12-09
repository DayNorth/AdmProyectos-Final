using System.Text.Json;
using PetaloVerde.Api;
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
            {"confirmationKey":"18031448-cc4d-4caa-8e3c-aa96cf344d09","customerId":1,"channel":"Local",
             "items":[{"productId":2,"quantity":3}],
             "delivery":{"address":"San José","scheduledOn":"2026-12-06","assignee":"Reparto",
                         "latitud":9.93,"longitud":-84.08,"ventanaInicio":"12:30:00","ventanaFin":"13:30:00"}}
            """;
        var pedido = JsonSerializer.Deserialize<SolicitudPedido>(SOLICITUD, opciones);
        if (pedido?.ClienteId != 1 || pedido.Elementos?[0]?.Cantidad != 3
            || pedido.Entrega is not { Responsable: "Reparto", Latitud: 9.93, Longitud: -84.08 }
            || pedido.Entrega.VentanaInicio != new TimeOnly(12, 30) || pedido.Entrega.VentanaFin != new TimeOnly(13, 30))
            throw new InvalidOperationException("El contrato de confirmación no es compatible.");
        var entregaAnterior = JsonSerializer.Deserialize<DatosEntrega>(
            """{"address":"San José","scheduledOn":"2026-12-06","scheduledAt":"11:30:00"}""", opciones);
        if (entregaAnterior?.HoraProgramada != new TimeOnly(11, 30))
            throw new InvalidOperationException("El horario del formulario anterior debe poder leerse.");

        var jsonEstado = JsonSerializer.Serialize(new ConteoEstado(EstadoPedido.EnCamino, 3), opciones);
        if (jsonEstado != """{"status":"OnTheWay","count":3}"""
            || JsonSerializer.Deserialize<DatosEstado>("""{"action":"Complete"}""", opciones)?.Accion != AccionPedido.Completar
            || JsonSerializer.Deserialize<DatosEstado>("""{"action":"Start","assignee":"Sofía"}""", opciones)?.Responsable != "Sofía"
            || CodigosEstado.Leer("Delivered") != EstadoPedido.Entregado
            || CodigosEstado.Guardar(EstadoPedido.Pendiente) != "Pending")
            throw new InvalidOperationException("Los estados del contrato HTTP o de PostgreSQL cambiaron.");

        var cliente = new Cliente { Nombre = "Ana", Correo = "ana@example.test", Telefono = "1", Direccion = "San José" };
        var jsonCliente = JsonSerializer.Serialize(new DetalleCliente(cliente, [], 0), opciones);
        using var documento = JsonDocument.Parse(jsonCliente);
        if (documento.RootElement.GetProperty("customer").GetProperty("name").GetString() != "Ana"
            || documento.RootElement.GetProperty("customer").GetProperty("email").GetString() != "ana@example.test"
            || documento.RootElement.GetProperty("orders").GetArrayLength() != 0
            || documento.RootElement.GetProperty("totalPurchases").GetDecimal() != 0)
            throw new InvalidOperationException("El contrato de clientes no es compatible.");
    }
}
