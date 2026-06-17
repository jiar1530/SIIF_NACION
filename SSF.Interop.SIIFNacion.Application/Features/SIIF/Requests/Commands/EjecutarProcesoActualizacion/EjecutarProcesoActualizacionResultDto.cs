namespace SSF.Interop.SIIFNacion.Application.Features.SIIF.Requests.Commands.EjecutarProcesoActualizacion;

public sealed class EjecutarProcesoActualizacionResultDto
{
    public string TipoProceso { get; set; } = string.Empty;
    public bool Exito { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public string? IdProceso { get; set; }
    public string? IdTransaccionOrigen { get; set; }
}
