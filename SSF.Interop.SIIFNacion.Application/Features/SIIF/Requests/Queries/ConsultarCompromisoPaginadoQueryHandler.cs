using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SSF.Interop.SIIFNacion.Application.Common.Auditoria;
using SSF.Interop.SIIFNacion.Application.Common.Interfaces.ExternalServices.SIIF;
using SSF.Interop.SIIFNacion.Application.Contracts.Persistence;
using SSF.Interop.SIIFNacion.Application.DTOs.Common;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Common;
using SSF.Interop.SIIFNacion.Application.Common.Utils;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Contracts;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Response;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Response.Contracts;
using SSF.Interop.SIIFNacion.Application.Exceptions;
using SSF.Interop.SIIFNacion.Domain.Cdp;

namespace SSF.Interop.SIIFNacion.Application.Features.SIIF.Requests.Queries
{
    public sealed class ConsultarCompromisoPaginadoQueryHandler
        : IRequestHandler<ConsultarCompromisoPaginadoQuery, ListaCompromisoOperacionResponseDto>
    {
        private readonly ISiifBudgetService _siifBudgetService;
        private readonly IDynCompromPaginRepository _repository;
        private readonly IDynCompromisoRepository _dynCompromisoRepository;
        private readonly IMediator _mediator;
        private readonly IAuditoriaLogger _audit;

        public ConsultarCompromisoPaginadoQueryHandler(
            ISiifBudgetService siifBudgetService,
            IDynCompromPaginRepository repository,
            IDynCompromisoRepository dynCompromisoRepository,
            IMediator mediator,
            IAuditoriaLogger audit)
        {
            _siifBudgetService = siifBudgetService;
            _repository        = repository;
            _dynCompromisoRepository = dynCompromisoRepository;
            _mediator          = mediator;
            _audit             = audit;
        }

        public async Task<ListaCompromisoOperacionResponseDto> Handle(
            ConsultarCompromisoPaginadoQuery request,
            CancellationToken cancellationToken)
        {
            var persistenciaLista = PersistenciaOperacionDto.Vacio();
            var persistenciaDetalle = PersistenciaOperacionDto.Vacio();
            var idTramite = Guid.NewGuid().ToString();
            var usuario   = request.LoginUsuarioSiifHeader;
            var totalSw   = Stopwatch.StartNew();

            await _audit.InfoAsync(
                idTramite,
                SiifPuntoDeControl.InicioFlujo,
                $"Inicio consulta CompromisoPaginado. PCI={request.PCI}, Vigencia={request.Vigencia}, Page={request.Page}, Size={request.Size}.",
                peticion: null, respuesta: null, tiempoRq: null, tiempoRs: null,
                estadoFinal: null, nmUserUpdate: usuario, cancellationToken);

            var headers = new SiifRequestHeaderDto
            {
                CodPci           = request.CodPciHeader,
                LoginUsuarioSiif = request.LoginUsuarioSiifHeader,
                Consecutivo      = request.ConsecutivoHeader,
                Hash             = request.HashHeader
            };

            var body = new ConsultaListaCompromisoPaginadaRequestDto
            {
                PaginationDto = new PaginationDto
                {
                    Page = request.Page,
                    Size = request.Size
                },
                ConsultaCompromiso = new ConsultaCompromisoFiltroDto
                {
                    PCI         = request.PCI,
                    FechaInicio = request.FechaInicio,
                    FechaFin    = request.FechaFin,
                    TipoGasto   = request.TipoGasto,
                    Rango       = request.Rango,
                    Vigencia    = request.Vigencia
                }
            };

            await _audit.InfoAsync(
                idTramite,
                SiifPuntoDeControl.EnvioRequestSiif,
                $"Enviando request a SIIF ConsultarListaCompromisoPaginadaAsync. Page={request.Page}.",
                peticion: JsonSerializer.Serialize(body), respuesta: null,
                tiempoRq: null, tiempoRs: null, estadoFinal: null,
                nmUserUpdate: usuario, cancellationToken);

            ConsultaListaCompromisoPaginadaResponseDto response;
            var siifSw = Stopwatch.StartNew();

            try
            {
                response = await _siifBudgetService
                    .ConsultarListaCompromisoPaginadaAsync(body, headers, cancellationToken);
                siifSw.Stop();
            }
            catch (Exception ex)
            {
                siifSw.Stop();
                totalSw.Stop();

                await _audit.ErrorAsync(
                    idTramite,
                    SiifPuntoDeControl.FinError,
                    $"Error llamando SIIF CompromisoPaginado. {ex.Message}",
                    peticion: JsonSerializer.Serialize(body), respuesta: null,
                    tiempoRq: null, tiempoRs: $"{totalSw.ElapsedMilliseconds} ms",
                    estadoFinal: SiifAuditoriaEstadoFinal.Fallido,
                    nmUserUpdate: usuario, exception: ex, cancellationToken);

                throw;
            }

            await _audit.InfoAsync(
                idTramite,
                SiifPuntoDeControl.RespuestaSiifRecibida,
                $"Respuesta recibida. Items={response?.consultaCompromisoSal?.Count ?? 0}.",
                peticion: null, respuesta: null,
                tiempoRq: null, tiempoRs: $"{siifSw.ElapsedMilliseconds} ms",
                estadoFinal: null, nmUserUpdate: usuario, cancellationToken);

            var items = response?.consultaCompromisoSal;

            if (items is { Count: > 0 })
            {
                var anioVigencia = request.Vigencia ?? DateTime.UtcNow.Year.ToString();
                
                var itemsFiltrados = items.ToList();

                if (itemsFiltrados.Any())
                {
                    var entidades = MapToEntities(itemsFiltrados, anioVigencia).ToList();

                    var swDelete = Stopwatch.StartNew();
                    await _repository.DeleteByAnioVigenciaAsync(anioVigencia, cancellationToken);
                    swDelete.Stop();

                    await _audit.InfoAsync(
                        idTramite,
                        SiifPuntoDeControl.ActualizacionBd,
                        $"Eliminación previa DYNTBLCOMPROMPAGIN completada (AnioVigencia={anioVigencia}, ms={swDelete.ElapsedMilliseconds}).",
                        peticion: null, respuesta: null, tiempoRq: null,
                        tiempoRs: $"{swDelete.ElapsedMilliseconds} ms",
                        estadoFinal: null, nmUserUpdate: usuario, cancellationToken);

                    var swInsert = Stopwatch.StartNew();
                    await _repository.SaveRangeAsync(entidades, cancellationToken);
                    swInsert.Stop();
                    persistenciaLista.RegistrosInsertados = entidades.Count;

                    await _audit.InfoAsync(
                        idTramite,
                        SiifPuntoDeControl.InsercionBd,
                        $"Inserción BD CompromisoPaginado OK. Count={entidades.Count}, AnioVigencia={anioVigencia}.",
                        peticion: null, respuesta: null, tiempoRq: null,
                        tiempoRs: $"{swInsert.ElapsedMilliseconds} ms",
                        estadoFinal: null, nmUserUpdate: usuario, cancellationToken);
                }
            }
            else
            {
                await _audit.InfoAsync(
                    idTramite,
                    SiifPuntoDeControl.ValidacionRespuesta,
                    "SIIF devolvió lista de compromisos vacía. No se persiste nada.",
                    peticion: null, respuesta: null, tiempoRq: null, tiempoRs: null,
                    estadoFinal: null, nmUserUpdate: usuario, cancellationToken);
            }

            totalSw.Stop();

            await _audit.InfoAsync(
                idTramite,
                SiifPuntoDeControl.FinExitoso,
                $"Fin flujo CompromisoPaginado exitoso. msTotal={totalSw.ElapsedMilliseconds}.",
                peticion: null, respuesta: null, tiempoRq: null,
                tiempoRs: $"{totalSw.ElapsedMilliseconds} ms",
                estadoFinal: SiifAuditoriaEstadoFinal.Exitoso,
                nmUserUpdate: usuario, cancellationToken);

            var persistenciaTotal = PersistenciaOperacionDto.Vacio();
            persistenciaTotal.Sumar(persistenciaLista);

            return new ListaCompromisoOperacionResponseDto
            {
                Siif = response ?? new ConsultaListaCompromisoPaginadaResponseDto(),
                PersistenciaListaPaginada = persistenciaLista,
                PersistenciaDetalleRp = persistenciaDetalle,
                Persistencia = persistenciaTotal
            };
        }

        private static IEnumerable<DynTblCompromPagin> MapToEntities(
            IEnumerable<ListaCompromisoItemDto> items,
            string anioVigencia)
        {
            var bnNow = (decimal)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var fechaActual = DateTime.Now;

            foreach (var item in items)
            {
                yield return new DynTblCompromPagin
                {
                    Oid       = Guid.NewGuid().ToString("N"),
                    NrVersion = 1,
                    BnCreated = bnNow,
                    FgEnabled = 1,
                    NmUserUpdate   = null,
                    DescripcionPci = item.DescripcionPCI,
                    // datetime en BD 4.0
                    FechaRegistro = ParseDateTimeNullable(item.FechaRegistro),
                    FechaCreacion = ParseDateTimeNullable(item.FechaCreacion),
                    Estado = item.Estado,
                    DescripcionDep = item.DescripcionDependencia,
                    CodPGasto     = item.CodigoPosicionGastos,
                    DesPGasto     = item.DescripcionPosicionGastos,
                    CodFuente      = item.CodigoFuente,
                    CodSituacion   = item.CodigoSituacion,
                    CodRecurso     = item.CodigoRecurso,
                    VlInicial     = SiifDecimalNormalizer.ParseDecimalNormalization(item.ValorInicial),
                    VlOperaciones = SiifDecimalNormalizer.ParseDecimalNormalization(item.ValorOperaciones),
                    // VlActual eliminado de BD; mapeamos en los dos nuevos campos
                    VlActualDeducciones = SiifDecimalNormalizer.ParseDecimalNormalization(item.ValorActual),
                    VlActualPosicion    = null,
                    SaldoUtilizar = SiifDecimalNormalizer.ParseDecimalNormalization(item.SaldoUtilizar),
                    NmRazonSocial   = item.NombreRazonSocial,
                    MedioPago    = item.MedioPago,
                    TipoCuenta   = item.TipoCuenta,
                    NnCuenta     = item.NumeroCuenta,
                    EstadoCuenta = item.EstadoCuenta,
                    NitEntFinan  = item.NitEntidadFinanciera,
                    DesEntFinan  = item.DescripcionEntidadFinanciera,
                    CodCdp       = ParseDecimalNullable(item.CDP),
                    Obligaciones = item.Obligaciones,
                    OrdenesPago  = item.OrdenesPago,
                    Reintegros   = item.Reintegros,
                    // datetime en BD 4.0
                    FechaDocSoporte  = ParseDateTimeNullable(item.FechaDocumentoSoporte),
                    TipoDocSoporte   = item.TipoDocumentoSoporte,
                    NumeroDocSoporte  = item.NumeroDocumentoSoporte,
                    // datetime en BD 4.0
                    FechaCarga   = fechaActual,
                    FechaActualiza = DateTime.Now
                };
            }
        }

        private static decimal? ParseDecimalNullable(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return null;
            return decimal.TryParse(valor.Trim(), NumberStyles.Any,
                                    CultureInfo.InvariantCulture, out var resultado)
                ? resultado
                : null;
        }

        private static DateTime? ParseDateTimeNullable(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return null;

            string[] formatos = {
                "yyyy-MM-dd", "dd/MM/yyyy", "dd-MM-yyyy",
                "yyyy-MM-ddTHH:mm:ss", "dd/MM/yyyy HH:mm:ss"
            };

            if (DateTime.TryParseExact(valor.Trim(), formatos,
                                          CultureInfo.InvariantCulture,
                                          DateTimeStyles.None, out var fecha))
                return fecha;

            if (DateTime.TryParse(valor.Trim(), out var parsed))
                return parsed;

            return null;
        }
    }
}
