using MediatR;
using SSF.Interop.SIIFNacion.Application.DTOs.Common;

namespace SSF.Interop.SIIFNacion.Application.Features.SIIF.Requests.Commands.EjecutarProcesoActualizacion;

/// <summary>
/// Despacha un proceso de actualización según <see cref="TipoProceso"/> hacia el handler MediatR correspondiente.
/// </summary>
public sealed class EjecutarProcesoActualizacionCommand
    : IRequest<OperacionSiifResponseDto<EjecutarProcesoActualizacionResultDto>>
{
    public const string TipoListaCompromisoRp = "LISTA_COMPROMISO_RP";
    public const string TipoCoordinarSincronizacionRp = "COORDINAR_SINCRONIZACION_RP";

    public string TipoProceso { get; set; } = string.Empty;
    public string? UsuarioSolicitante { get; set; }
    public string? IdProceso { get; set; }
    public string? IdTransaccionOrigen { get; set; }

    public string? CodPciHeader { get; set; }
    public string? LoginUsuarioSiifHeader { get; set; }
    public string? ConsecutivoHeader { get; set; }
    public string? HashHeader { get; set; }

    // LISTA_COMPROMISO_RP
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 50;
    public string? PCI { get; set; }
    public string? FechaInicio { get; set; }
    public string? FechaFin { get; set; }
    public string? TipoGasto { get; set; }
    public string? Rango { get; set; }
    public string? Vigencia { get; set; }

    // COORDINAR_SINCRONIZACION_RP
    public int Anio { get; set; }
}
