using Microsoft.EntityFrameworkCore;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia;

internal static class ClientesInventarioDemostracion
{
    internal static async Task<IReadOnlyList<Cliente>> Cargar(ContextoPiloto baseDatos)
    {
        Cliente[] clientes =
        [
            new() { Nombre = "Gabriela Soto", Correo = "gabriela.soto@example.test", Telefono = "8888-0131", Direccion = "Barrio Dent, San Pedro" },
            new() { Nombre = "Luis Chaves", Correo = "luis.chaves@example.test", Telefono = "8888-0132", Direccion = "San Francisco de Dos Ríos, San José" },
            new() { Nombre = "Cafetería Patio Níspero", Correo = "patio.nispero@example.test", Telefono = "2222-0133", Direccion = "Barrio Escalante, San José" },
            new() { Nombre = "María Fernanda León", Correo = "maria.leon@example.test", Telefono = "8888-0134", Direccion = "San Joaquín, Heredia" }
        ];
        var correos = clientes.Select(cliente => cliente.Correo).ToArray();
        var registrados = await baseDatos.Clientes.Where(cliente => correos.Contains(cliente.Correo))
            .OrderBy(cliente => cliente.Id).ToListAsync();
        var existentes = registrados.Select(cliente => cliente.Correo).ToHashSet();
        var nuevos = clientes.Where(cliente => !existentes.Contains(cliente.Correo)).ToArray();
        baseDatos.Clientes.AddRange(nuevos);
        await baseDatos.SaveChangesAsync();
        return [.. registrados.DistinctBy(cliente => cliente.Correo), .. nuevos];
    }
}
