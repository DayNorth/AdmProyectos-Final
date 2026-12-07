using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record ActividadCliente(Cliente Cliente, int Pedidos, int ComprasRecientes, decimal ImporteReciente);
