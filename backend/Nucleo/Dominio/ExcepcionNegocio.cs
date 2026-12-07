namespace PetaloVerde.Nucleo.Dominio;

public sealed class ExcepcionNegocio(string mensaje, int estado = 400) : Exception(mensaje)
{
    public int Estado { get; } = estado;
}
