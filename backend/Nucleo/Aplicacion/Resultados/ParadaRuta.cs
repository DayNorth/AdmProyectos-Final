namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record ParadaRuta(int PedidoId, string Cliente, string Direccion, TimeOnly InicioEntrega,
    TimeOnly VentanaInicio, TimeOnly VentanaFin, double Latitud, double Longitud);
