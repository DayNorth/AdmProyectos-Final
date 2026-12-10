using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Dominio;

internal static class VerificarOperacion
{
    internal static async Task Ejecutar()
    {
        var dia = new DateOnly(2026, 12, 7);
        var cliente = new Cliente { Nombre = "Ana", Correo = "ana@example.test", Telefono = "1", Direccion = "" };
        Pedido Entregado(int id, int hora) => new()
        {
            Id = id, Canal = "Local", Cliente = cliente, Entrega = new Entrega
            {
                Direccion = "", FechaProgramada = dia, HoraProgramada = new(8, 30), Franja = "manana", Responsable = "Repartidor Carro",
                Estado = EstadoPedido.Entregado, FechaEntrega = new DateTimeOffset(2026, 12, 7, hora, 0, 0, TimeSpan.FromHours(-6)).ToUniversalTime(),
            },
        };
        MovimientoFlor Flor(int cantidad, int dias) => new(dia.AddDays(dias), cantidad);

        var consultas = new ConsultasRutasPrueba([Entregado(1, 10), Entregado(2, 13)], 
            [Flor(2, 0), Flor(5, -1), Flor(9, -2)], [Flor(20, 0), Flor(25, -1), Flor(90, -2)]);
        var resumen = await new ServicioReportes(consultas, TimeProvider.System).Operacion(dia, dia, CancellationToken.None);
        if (resumen is not { EntregasRealizadas: 2, EntregasConHorario: 2, EntregasATiempo: 1, UnidadesMermadas: 2, UnidadesRecibidas: 20,
            UnidadesMermadasAnterior: 5, UnidadesRecibidasAnterior: 25 })
            throw new InvalidOperationException("La puntualidad o la comparación de merma no son correctas: " + resumen);
    }
}
