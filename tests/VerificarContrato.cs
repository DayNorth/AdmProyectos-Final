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
             "delivery":{"address":"San José","scheduledOn":"2026-12-06","scheduledAt":"12:30:00","assignee":"Reparto"}}
            """;
        var pedido = JsonSerializer.Deserialize<SolicitudPedido>(SOLICITUD, opciones);
        if (pedido?.ClienteId != 1 || pedido.Elementos?[0]?.Cantidad != 3 || pedido.Entrega?.Responsable != "Reparto")
            throw new InvalidOperationException("El contrato de confirmación no es compatible.");

        var jsonEstado = JsonSerializer.Serialize(new ConteoEstado(EstadoPedido.EnCamino, 3), opciones);
        if (jsonEstado != """{"status":"OnTheWay","count":3}"""
            || JsonSerializer.Deserialize<DatosEstado>("""{"action":"Complete"}""", opciones)?.Accion != AccionPedido.Completar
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
