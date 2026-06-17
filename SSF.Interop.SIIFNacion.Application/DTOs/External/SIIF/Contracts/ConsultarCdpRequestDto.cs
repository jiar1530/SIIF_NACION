using System.Text.Json.Serialization;

namespace SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Contracts
{
    public sealed class ConsultarCdpRequestDto
    {
        [JsonPropertyName("IdentificacionPCI")]
        public string? IdentificacionPCI { get; set; } = default!;

        [JsonPropertyName("ConsecutivoCDP")]
        public string? ConsecutivoCDP { get; set; } = default!;

        /// <summary>Número de solicitud CDP enviado a SIIF (mapeado desde NNSOLICITUDCDP en DYNTBLCDPPAGINADO).</summary>
        [JsonPropertyName("CodSolCDP")]
        public string? CodSolCDP { get; set; }
    }
}
