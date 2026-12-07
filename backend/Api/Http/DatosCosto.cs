using System.Text.Json.Serialization;

namespace PetaloVerde.Api.Http;

internal sealed record DatosCosto([property: JsonRequired] decimal CostoUnitario);
