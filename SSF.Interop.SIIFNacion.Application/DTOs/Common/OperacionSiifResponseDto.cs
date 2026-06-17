using System.Text.Json.Serialization;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Response.Contracts;

namespace SSF.Interop.SIIFNacion.Application.DTOs.Common;

/// <summary>
/// Respuesta HTTP con payload de negocio/SIIF y resumen de persistencia en BD.
/// </summary>
public sealed class OperacionSiifResponseDto<TSiif>
{
    [JsonPropertyName("siif")]
    public TSiif? Siif { get; set; }

    [JsonPropertyName("persistencia")]
    public PersistenciaOperacionDto Persistencia { get; set; } = PersistenciaOperacionDto.Vacio();
}

/// <summary>
/// Wrapper para <c>lista-compromisopresupuestal-RP</c> con desglose por fase y total.
/// </summary>
public sealed class ListaCompromisoOperacionResponseDto
{
    [JsonPropertyName("siif")]
    public ConsultaListaCompromisoPaginadaResponseDto? Siif { get; set; }

    [JsonPropertyName("persistencia")]
    public PersistenciaOperacionDto Persistencia { get; set; } = PersistenciaOperacionDto.Vacio();

    [JsonPropertyName("persistenciaListaPaginada")]
    public PersistenciaOperacionDto PersistenciaListaPaginada { get; set; } = PersistenciaOperacionDto.Vacio();

    [JsonPropertyName("persistenciaDetalleRp")]
    public PersistenciaOperacionDto PersistenciaDetalleRp { get; set; } = PersistenciaOperacionDto.Vacio();
}
