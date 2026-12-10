using System.Globalization;
using PetaloVerde.Nucleo.Aplicacion;

namespace PetaloVerde.Api;

internal static class ConfiguracionDeposito
{
    internal static DepositoReparto Leer(IConfiguration configuracion)
    {
        var latitud = configuracion["Deposito:Latitud"];
        var longitud = configuracion["Deposito:Longitud"];
        var usarDemostracion = configuracion.GetValue<bool>("DatosDemostracion")
            && string.IsNullOrWhiteSpace(latitud) && string.IsNullOrWhiteSpace(longitud);
        var nombre = configuracion["Deposito:Nombre"]?.Trim();

        return new DepositoReparto(
            string.IsNullOrEmpty(nombre) ? (usarDemostracion ? "Bodega de demostración · Cartago" : "Bodega de Pétalo Verde") : nombre,
            usarDemostracion ? 9.864 : LeerCoordenada(latitud),
            usarDemostracion ? -83.921 : LeerCoordenada(longitud));
    }

    private static double? LeerCoordenada(string? valor) =>
        double.TryParse(valor, NumberStyles.Float, CultureInfo.InvariantCulture, out var coordenada) ? coordenada : null;
}
