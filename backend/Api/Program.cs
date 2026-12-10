using Microsoft.EntityFrameworkCore;
using PetaloVerde.Api;
using PetaloVerde.Api.Http;
using PetaloVerde.Api.Persistencia;
using PetaloVerde.Api.Procesos;
using PetaloVerde.Api.Seguridad;
using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Dominio;

var constructor = WebApplication.CreateBuilder(args);
var conexion = constructor.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("Configurá ConnectionStrings__Postgres.");
constructor.Services.AddDbContext<ContextoPiloto>(opciones => opciones.UseNpgsql(conexion));

if (args.Contains("--esquema"))
{
    await using var baseDatos = new ContextoPiloto(new DbContextOptionsBuilder<ContextoPiloto>().UseNpgsql(conexion).Options);
    Console.WriteLine(baseDatos.Database.GenerateCreateScript());
    return;
}

constructor.Services.AddSingleton(TimeProvider.System);
constructor.Services.AddSingleton(ConfiguracionDeposito.Leer(constructor.Configuration));
constructor.Services.AddScoped<RepositorioPostgres>();
constructor.Services.AddScoped<IRepositorioPedidos>(servicios => servicios.GetRequiredService<RepositorioPostgres>());
constructor.Services.AddScoped<IRepositorioCatalogo>(servicios => servicios.GetRequiredService<RepositorioPostgres>());
constructor.Services.AddScoped<IConsultasPiloto>(servicios => servicios.GetRequiredService<RepositorioPostgres>());
constructor.Services.AddScoped<ServicioPedidos>();
constructor.Services.AddScoped<ServicioCatalogo>();
constructor.Services.AddScoped<ServicioReportes>();
constructor.Services.AddScoped<ServicioRutas>();
constructor.Services.AddHostedService<GeneradorPronosticos>();
ConfiguracionAcceso.Registrar(constructor);
constructor.Services.ConfigureHttpJsonOptions(opciones => ContratoHttp.Configurar(opciones.SerializerOptions));

var aplicacion = constructor.Build();
aplicacion.UseMiddleware<ProteccionHttp>();
aplicacion.UseRateLimiter();
aplicacion.UseAuthentication();
aplicacion.UseAuthorization();
aplicacion.UseDefaultFiles();
aplicacion.UseStaticFiles();
RutasPiloto.Configurar(aplicacion);
aplicacion.MapFallbackToFile("index.html");

await using (var alcance = aplicacion.Services.CreateAsyncScope())
{
    var baseDatos = alcance.ServiceProvider.GetRequiredService<ContextoPiloto>();
    await PreparacionBaseDatos.Migrar(baseDatos);
    if (constructor.Configuration.GetValue<bool>("DatosDemostracion"))
        await PreparacionBaseDatos.CargarDemostracion(baseDatos, Reglas.Hoy(TimeProvider.System));
}
await aplicacion.RunAsync();
