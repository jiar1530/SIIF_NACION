using MediatR;
using SSF.Interop.SIIFNacion.Application.Common.Auditoria;
using SSF.Interop.SIIFNacion.Application.DTOs.Common;
using SSF.Interop.SIIFNacion.Application.Exceptions;
using SSF.Interop.SIIFNacion.Application.Features.SIIF.Requests.Commands.CoordinadorSincronizacionRp;
using SSF.Interop.SIIFNacion.Application.Features.SIIF.Requests.Queries;

namespace SSF.Interop.SIIFNacion.Application.Features.SIIF.Requests.Commands.EjecutarProcesoActualizacion;

public sealed class EjecutarProcesoActualizacionCommandHandler
    : IRequestHandler<EjecutarProcesoActualizacionCommand, OperacionSiifResponseDto<EjecutarProcesoActualizacionResultDto>>
{
    private readonly IMediator _mediator;
    private readonly IAuditoriaLogger _audit;

    public EjecutarProcesoActualizacionCommandHandler(IMediator mediator, IAuditoriaLogger audit)
    {
        _mediator = mediator;
        _audit = audit;
    }

    public async Task<OperacionSiifResponseDto<EjecutarProcesoActualizacionResultDto>> Handle(
        EjecutarProcesoActualizacionCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.TipoProceso))
            throw new BadRequestException("TipoProceso es obligatorio.");

        var idTramite = request.IdTransaccionOrigen ?? Guid.NewGuid().ToString();
        var usuario = request.LoginUsuarioSiifHeader ?? request.UsuarioSolicitante;
        var tipo = request.TipoProceso.Trim().ToUpperInvariant();

        await _audit.InfoAsync(
            idTramite,
            SiifPuntoDeControl.InicioFlujo,
            $"Inicio EjecutarProcesoActualizacion. TipoProceso={tipo}, IdProceso={request.IdProceso}.",
            null,
            null,
            null,
            null,
            null,
            usuario,
            cancellationToken);

        OperacionSiifResponseDto<EjecutarProcesoActualizacionResultDto> respuesta;

        switch (tipo)
        {
            case EjecutarProcesoActualizacionCommand.TipoListaCompromisoRp:
                respuesta = await EjecutarListaCompromisoAsync(request, idTramite, usuario, cancellationToken);
                break;

            case EjecutarProcesoActualizacionCommand.TipoCoordinarSincronizacionRp:
                respuesta = await EjecutarCoordinarRpAsync(request, idTramite, usuario, cancellationToken);
                break;

            default:
                throw new BadRequestException(
                    $"TipoProceso '{request.TipoProceso}' no soportado. Valores: {EjecutarProcesoActualizacionCommand.TipoListaCompromisoRp}, {EjecutarProcesoActualizacionCommand.TipoCoordinarSincronizacionRp}.");
        }

        await _audit.InfoAsync(
            idTramite,
            SiifPuntoDeControl.FinExitoso,
            $"Fin EjecutarProcesoActualizacion. TipoProceso={tipo}, Exito={respuesta.Siif?.Exito}. " +
            $"insertados={respuesta.Persistencia.RegistrosInsertados}, actualizados={respuesta.Persistencia.RegistrosActualizados}, " +
            $"deshabilitados={respuesta.Persistencia.RegistrosDeshabilitados}, eliminados={respuesta.Persistencia.RegistrosEliminados}, omitidos={respuesta.Persistencia.RegistrosOmitidos}.",
            null,
            null,
            null,
            null,
            respuesta.Siif?.Exito == true ? SiifAuditoriaEstadoFinal.Exitoso : SiifAuditoriaEstadoFinal.Parcial,
            usuario,
            cancellationToken);

        return respuesta;
    }

    private async Task<OperacionSiifResponseDto<EjecutarProcesoActualizacionResultDto>> EjecutarListaCompromisoAsync(
        EjecutarProcesoActualizacionCommand request,
        string idTramite,
        string? usuario,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.PCI))
            throw new BadRequestException("PCI es obligatorio para LISTA_COMPROMISO_RP.");
        if (string.IsNullOrWhiteSpace(request.FechaInicio) || string.IsNullOrWhiteSpace(request.FechaFin))
            throw new BadRequestException("FechaInicio y FechaFin son obligatorias para LISTA_COMPROMISO_RP.");

        var inner = await _mediator.Send(
            new ConsultarCompromisoPaginadoQuery
            {
                CodPciHeader = request.CodPciHeader,
                LoginUsuarioSiifHeader = request.LoginUsuarioSiifHeader,
                ConsecutivoHeader = request.ConsecutivoHeader,
                HashHeader = request.HashHeader,
                Page = request.Page > 0 ? request.Page : 1,
                Size = request.Size > 0 ? request.Size : 50,
                PCI = request.PCI,
                FechaInicio = request.FechaInicio,
                FechaFin = request.FechaFin,
                TipoGasto = request.TipoGasto,
                Rango = request.Rango,
                Vigencia = request.Vigencia
            },
            cancellationToken);

        return new OperacionSiifResponseDto<EjecutarProcesoActualizacionResultDto>
        {
            Siif = new EjecutarProcesoActualizacionResultDto
            {
                TipoProceso = EjecutarProcesoActualizacionCommand.TipoListaCompromisoRp,
                Exito = true,
                Mensaje = "Proceso LISTA_COMPROMISO_RP completado.",
                IdProceso = request.IdProceso,
                IdTransaccionOrigen = idTramite
            },
            Persistencia = inner.Persistencia
        };
    }

    private async Task<OperacionSiifResponseDto<EjecutarProcesoActualizacionResultDto>> EjecutarCoordinarRpAsync(
        EjecutarProcesoActualizacionCommand request,
        string idTramite,
        string? usuario,
        CancellationToken cancellationToken)
    {
        if (request.Anio < 2000 || request.Anio > 2100)
            throw new BadRequestException($"Anio '{request.Anio}' no válido (2000-2100).");

        var inner = await _mediator.Send(
            new CoordinarSincronizacionRpCommand
            {
                Anio = request.Anio,
                CodPciHeader = request.CodPciHeader,
                LoginUsuarioSiifHeader = request.LoginUsuarioSiifHeader,
                ConsecutivoHeader = request.ConsecutivoHeader,
                HashHeader = request.HashHeader
            },
            cancellationToken);

        var exito = inner.Siif?.Exito ?? false;

        return new OperacionSiifResponseDto<EjecutarProcesoActualizacionResultDto>
        {
            Siif = new EjecutarProcesoActualizacionResultDto
            {
                TipoProceso = EjecutarProcesoActualizacionCommand.TipoCoordinarSincronizacionRp,
                Exito = exito,
                Mensaje = inner.Siif?.Mensaje ?? "Sin mensaje",
                IdProceso = request.IdProceso,
                IdTransaccionOrigen = idTramite
            },
            Persistencia = inner.Persistencia
        };
    }
}
