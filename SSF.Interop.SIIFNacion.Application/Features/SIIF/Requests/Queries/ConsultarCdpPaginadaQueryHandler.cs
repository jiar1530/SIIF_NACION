using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SSF.Interop.SIIFNacion.Application.Common.Auditoria;
using SSF.Interop.SIIFNacion.Application.Common.Interfaces.ExternalServices.SIIF;
using SSF.Interop.SIIFNacion.Application.Common.SIIF;
using SSF.Interop.SIIFNacion.Application.Contracts.Persistence;
using SSF.Interop.SIIFNacion.Application.DTOs.Common;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Common;
using SSF.Interop.SIIFNacion.Application.Common.Utils;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Contracts;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Response.Contracts;
using SSF.Interop.SIIFNacion.Application.Exceptions;
using SSF.Interop.SIIFNacion.Domain.Cdp;

namespace SSF.Interop.SIIFNacion.Application.Features.SIIF.Requests.Queries
{
    public sealed class ConsultarCdpPaginadaQueryHandler : IRequestHandler<ConsultarCdpPaginadaQuery, OperacionSiifResponseDto<ConsultaListaCdpPaginadaResponseDto>>
    {
        public const int CdpPageSizeMax = 50;

        private readonly ISiifBudgetService _siifBudgetService;
        private readonly ICdpPaginadoRepository _repository;
        private readonly IAuditoriaLogger _audit;

        public ConsultarCdpPaginadaQueryHandler(
            ISiifBudgetService siifBudgetService, 
            ICdpPaginadoRepository repository, 
            IAuditoriaLogger audit)
        {
            _siifBudgetService = siifBudgetService;
            _repository = repository;
            _audit = audit;
        }

        public async Task<OperacionSiifResponseDto<ConsultaListaCdpPaginadaResponseDto>> Handle(ConsultarCdpPaginadaQuery request, CancellationToken cancellationToken)
        {
            if (request.PCIConsulta != "36-01-07")
            {
                throw new UnauthorizedEntityException($"El código PCI '{request.PCIConsulta}' no está autorizado para esta entidad.");
            }

            var persistencia = PersistenciaOperacionDto.Vacio();
            var idTramite = Guid.NewGuid().ToString();

            var usuario = request.LoginUsuarioSiifHeader;

            var totalSw = Stopwatch.StartNew();

            var anioVigencia = SiifVigenciaPeriodo.ResolveAnioVigenciaFromDateStrings(
                request.FechaRegistroIni,
                request.FechaRegistroFin,
                nameof(request.FechaRegistroIni),
                nameof(request.FechaRegistroFin));

            await _audit.InfoAsync(
                idTramite,
                SiifPuntoDeControl.InicioFlujo,
                $"Inicio consulta CDP paginada SIIF. anioVigencia={anioVigencia}.",
                peticion: null,
                respuesta: null,
                tiempoRq: null,
                tiempoRs: null,
                estadoFinal: null,
                nmUserUpdate: usuario,
                cancellationToken);

            var headers = new SiifRequestHeaderDto
            {
                CodPci = request.CodPciHeader,
                LoginUsuarioSiif = request.LoginUsuarioSiifHeader,
                Consecutivo = request.ConsecutivoHeader,
                Hash = request.HashHeader
            };

            var listacdp = new ConsultaListaCdpFiltroDto
            {
                PCIConsulta = request.PCIConsulta,
                PCISubUnidades = request.PCISubUnidades,
                FechaRegistroIni = request.FechaRegistroIni,
                FechaRegistroFin = request.FechaRegistroFin,
                TipoGasto = request.TipoGasto,
                Rango = request.Rango
            };

            var bnCreated = (decimal)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var FechaCarga = DateTime.Now;

            ConsultaListaCdpPaginadaResponseDto? ultimaRespuesta = null;

            var page = 1;

            int? totalSiif = null;

            var deshabilitoPreviosDeEstaVigencia = false;

            var iteraciones = 0;
            var totalMsConsumoSiif = 0L;

            try
            {
                while (true)
                {
                    var body = new ConsultaListaCdpPaginadaRequestDto
                    {
                        PaginationDto = new PaginationDto { Page = page, Size = CdpPageSizeMax },
                        ConsultaListaCDP = listacdp
                    };

                    await _audit.InfoAsync(
                        idTramite,
                        SiifPuntoDeControl.EnvioRequestSiif,
                        $"Envío request SIIF CDP paginada (page={page}, size={CdpPageSizeMax}, anioVigencia={anioVigencia}).",
                        peticion: JsonSerializer.Serialize(body),
                        respuesta: null,
                        tiempoRq: null,
                        tiempoRs: null,
                        estadoFinal: null,
                        nmUserUpdate: usuario,
                        cancellationToken);

                    var siifSw = Stopwatch.StartNew();
                    
                    var response = await _siifBudgetService.ConsultarListaCdpPaginadaAsync(body, headers, cancellationToken);
                    siifSw.Stop();
                    iteraciones++;
                    totalMsConsumoSiif += siifSw.ElapsedMilliseconds;
                    ultimaRespuesta = response;

                    await _audit.InfoAsync(
                        idTramite,
                        SiifPuntoDeControl.RespuestaSiifRecibida,
                        $"Respuesta recibida SIIF CDP paginada (page={page}). success={response.Success}.",
                        peticion: null,
                        respuesta: response.Data.ToString(),
                        tiempoRq: null,
                        tiempoRs: $"{siifSw.ElapsedMilliseconds} ms",
                        estadoFinal: null,
                        nmUserUpdate: usuario,
                        cancellationToken);

                    if (!response.Success)
                    {
                        await _audit.ErrorAsync(
                            idTramite,
                            SiifPuntoDeControl.ValidacionRespuesta,
                            $"SIIF no devolvió éxito al consultar CDP paginado (página {page}). {response.Message}",
                            peticion: JsonSerializer.Serialize(body),
                            respuesta: response.Data.ToString(),
                            tiempoRq: null,
                            tiempoRs: $"{siifSw.ElapsedMilliseconds} ms",
                            estadoFinal: SiifAuditoriaEstadoFinal.Fallido,
                            nmUserUpdate: usuario,
                            exception: null,
                            cancellationToken);
                        throw new BadRequestException(
                            $"SIIF no devolvió éxito al consultar CDP paginado (página {page}). {response.Message}");
                    }

                    var root = response.Data;
                    if (root.ValueKind != JsonValueKind.Object)
                        break;

                    var dataBlock = ResolveDataBlock(root);
                    if (!TryGetConsultaCdpSal(dataBlock, out var cdps))
                        break;

                    if (totalSiif is null)
                        totalSiif = ReadTotal(dataBlock);

                    var count = cdps.GetArrayLength();
                    if (count == 0)
                        break;

                    var cdpsFiltrados = cdps.EnumerateArray()
                        .Where(x => IsPciMatch(x))
                        .ToList();

                    if (cdpsFiltrados.Any())
                    {
                        if (!deshabilitoPreviosDeEstaVigencia)
                        {
                            var swBd = Stopwatch.StartNew();
                            await _repository.DeleteByAnioVigenciaAsync(anioVigencia, cancellationToken);
                            swBd.Stop();
                            deshabilitoPreviosDeEstaVigencia = true;

                            persistencia.RegistrosDeshabilitados = 1;

                            await _audit.InfoAsync(
                                idTramite,
                                SiifPuntoDeControl.ActualizacionBd,
                                $"Eliminación previa DYNTBLCDPPAGINADO completada (anioVigencia={anioVigencia}, ms={swBd.ElapsedMilliseconds}).",
                                peticion: null,
                                respuesta: null,
                                tiempoRq: null,
                                tiempoRs: $"{swBd.ElapsedMilliseconds} ms",
                                estadoFinal: null,
                                nmUserUpdate: usuario,
                                cancellationToken);
                        }

                        var nuevosCdps = new List<CdpPaginado>(cdpsFiltrados.Count);
                        foreach (var cdp in cdpsFiltrados)
                        {
                            nuevosCdps.Add(MapCdpItem(cdp, anioVigencia, bnCreated, FechaCarga));
                        }

                        var swInsert = Stopwatch.StartNew();
                        await _repository.SaveRangeAsync(nuevosCdps, cancellationToken);
                        swInsert.Stop();
                        
                        persistencia.RegistrosInsertados += nuevosCdps.Count;

                        await _audit.InfoAsync(
                            idTramite,
                            SiifPuntoDeControl.InsercionBd,
                            $"Inserción BD CDP paginado completada (page={page}, count={nuevosCdps.Count}).",
                            peticion: null,
                            respuesta: null,
                            tiempoRq: null,
                            tiempoRs: $"{swInsert.ElapsedMilliseconds} ms",
                            estadoFinal: null,
                            nmUserUpdate: usuario,
                            cancellationToken);
                    }

                    if (totalSiif is { } t && page * CdpPageSizeMax >= t)
                        break;

                    if (count < CdpPageSizeMax)
                        break;

                    page++;
                }
            }
            catch (Exception ex)
            {
                totalSw.Stop();
                await _audit.ErrorAsync(
                    idTramite,
                    SiifPuntoDeControl.FinError,
                    $"Fin flujo CDP paginada con error. iteraciones={iteraciones}, msSiif={totalMsConsumoSiif}, msTotal={totalSw.ElapsedMilliseconds}.",
                    peticion: null,
                    respuesta: null,
                    tiempoRq: null,
                    tiempoRs: $"{totalSw.ElapsedMilliseconds} ms",
                    estadoFinal: SiifAuditoriaEstadoFinal.Fallido,
                    nmUserUpdate: usuario,
                    exception: ex,
                    cancellationToken);
                throw;
            }

            totalSw.Stop();
            await _audit.InfoAsync(
                idTramite,
                SiifPuntoDeControl.FinExitoso,
                $"Fin flujo CDP paginada exitoso. iteraciones={iteraciones}, msSiif={totalMsConsumoSiif}, msTotal={totalSw.ElapsedMilliseconds}.",
                peticion: null,
                respuesta: null,
                tiempoRq: null,
                tiempoRs: $"{totalSw.ElapsedMilliseconds} ms",
                estadoFinal: SiifAuditoriaEstadoFinal.Exitoso,
                nmUserUpdate: usuario,
                cancellationToken);

            return new OperacionSiifResponseDto<ConsultaListaCdpPaginadaResponseDto>
            {
                Siif = ultimaRespuesta ?? new ConsultaListaCdpPaginadaResponseDto(),
                Persistencia = persistencia
            };
        }

        private static bool IsPciMatch(JsonElement cdp)
        {
            foreach (var propName in new[] { "CodigoPCIConexion", "CodigoPCI", "Pci", "CodigoSubunidad" })
            {
                if (cdp.TryGetProperty(propName, out var prop) && prop.ValueKind == JsonValueKind.String)
                {
                    var val = prop.GetString()?.Trim();
                    if (!string.IsNullOrEmpty(val))
                    {
                        return val == "36-01-07" || val == "36-01-07-000";
                    }
                }
            }
            return false;
        }

        private static string? GetString(JsonElement el, string propName)
        {
            return el.TryGetProperty(propName, out var prop) && prop.ValueKind == JsonValueKind.String
                ? prop.GetString()
                : null;
        }


        private static JsonElement ResolveDataBlock(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object)
                return default;

            if (root.TryGetProperty("Data", out var nested) && nested.ValueKind == JsonValueKind.Object)
                return nested;

            return root;
        }

        private static bool TryGetConsultaCdpSal(JsonElement dataBlock, out JsonElement lista)
        {
            lista = default;
            if (dataBlock.ValueKind != JsonValueKind.Object)
                return false;

            return dataBlock.TryGetProperty("ConsultaCDPSal", out lista) && lista.ValueKind == JsonValueKind.Array;
        }

        private static int? ReadTotal(JsonElement dataBlock)
        {
            if (dataBlock.ValueKind != JsonValueKind.Object)
                return null;

            if (!dataBlock.TryGetProperty("Total", out var totalEl) || totalEl.ValueKind != JsonValueKind.Number)
                return null;

            return totalEl.TryGetInt32(out var i) ? i : (int)totalEl.GetInt64();
        }

        private static CdpPaginado MapCdpItem(JsonElement cdp, string anioVigencia, decimal bnCreated, DateTime FechaCarga)
        {
            // DtRegistro y DtCreacion ahora son DateTime en BD 4.0
            DateTime? dtRegistro = null;
            if (cdp.TryGetProperty("FechaRegistro", out var prop7) && prop7.ValueKind == JsonValueKind.String)
                if (DateTime.TryParse(prop7.GetString(), out var parsedRegistro))
                    dtRegistro = parsedRegistro;

            DateTime? dtCreacion = null;
            if (cdp.TryGetProperty("FechaCreacion", out var prop8) && prop8.ValueKind == JsonValueKind.String)
                if (DateTime.TryParse(prop8.GetString(), out var parsedCreacion))
                    dtCreacion = parsedCreacion;

            // NnDocumento ahora es decimal? (numeric 28,0)
            decimal? nnDocumento = null;
            if (cdp.TryGetProperty("NumeroDocumento", out var prop6))
            {
                if (prop6.ValueKind == JsonValueKind.Number)
                    nnDocumento = prop6.GetDecimal();
                else if (prop6.ValueKind == JsonValueKind.String &&
                         decimal.TryParse(prop6.GetString(),
                             System.Globalization.NumberStyles.Any,
                             System.Globalization.CultureInfo.InvariantCulture,
                             out var parsed))
                    nnDocumento = parsed;
            }

            return new CdpPaginado
            {
                Oid = Guid.NewGuid().ToString("N"),
                NrVersion = 1,
                BnCreated = bnCreated,
                FgEnabled = 1,
                CodPciConexion = cdp.TryGetProperty("CodigoPCIConexion", out var prop1) && prop1.ValueKind != JsonValueKind.Null ? prop1.GetString() : null,
                DescPciConexion = cdp.TryGetProperty("DescripcionPCIConexion", out var prop2) && prop2.ValueKind != JsonValueKind.Null ? prop2.GetString() : null,
                CodSubNidad = cdp.TryGetProperty("CodigoSubunidad", out var prop3) && prop3.ValueKind != JsonValueKind.Null ? prop3.GetString() : null,
                DescripcionSubunidad = cdp.TryGetProperty("DescripcionSubunidad", out var propSub) && propSub.ValueKind != JsonValueKind.Null ? propSub.GetString() : null,
                NnSolicitudCdp = cdp.TryGetProperty("NumeroSolicitudCDP", out var prop5) && prop5.ValueKind == JsonValueKind.Number ? prop5.GetDecimal() : (decimal?)null,
                NnDocumento = nnDocumento,
                DtRegistro = dtRegistro,
                DtCreacion = dtCreacion,
                TipoCdp = cdp.TryGetProperty("TipoCDP", out var prop9) && prop9.ValueKind != JsonValueKind.Null ? prop9.GetString() : null,
                Estado = cdp.TryGetProperty("Estado", out var prop10) && prop10.ValueKind != JsonValueKind.Null ? prop10.GetString() : null,
                Objeto = cdp.TryGetProperty("Objeto", out var prop11) && prop11.ValueKind != JsonValueKind.Null ? prop11.GetString() : null,
                CodDepAfectacio = cdp.TryGetProperty("CodigoDependenciaAfectacion", out var prop12) && prop12.ValueKind != JsonValueKind.Null ? prop12.GetString() : null,
                DesDepAfectacio = cdp.TryGetProperty("DescripcionDependenciaAfectacion", out var prop13) && prop13.ValueKind != JsonValueKind.Null ? prop13.GetString() : null,
                CodPosGasto = cdp.TryGetProperty("CodigoPosicionGasto", out var prop14) && prop14.ValueKind != JsonValueKind.Null ? prop14.GetString() : null,
                DesPosGasto = cdp.TryGetProperty("DescripcionPosicionGasto", out var prop15) && prop15.ValueKind != JsonValueKind.Null ? prop15.GetString() : null,
                CodFuente = cdp.TryGetProperty("CodigoFuente", out var prop16) && prop16.ValueKind != JsonValueKind.Null ? prop16.GetString() : null,
                DesFuente = cdp.TryGetProperty("DescripcionFuente", out var prop17) && prop17.ValueKind != JsonValueKind.Null ? prop17.GetString() : null,
                CodRecurso = cdp.TryGetProperty("CodigoRecurso", out var prop18) && prop18.ValueKind != JsonValueKind.Null ? prop18.GetString() : null,
                DesRecurso = cdp.TryGetProperty("DescripcionRecurso", out var prop19) && prop19.ValueKind != JsonValueKind.Null ? prop19.GetString() : null,
                CodigoSituacion = cdp.TryGetProperty("CodigoSituacion", out var prop20) && prop20.ValueKind != JsonValueKind.Null ? prop20.GetString() : null,
                DesSituacion = cdp.TryGetProperty("DescripcionSituacion", out var prop21) && prop21.ValueKind != JsonValueKind.Null ? prop21.GetString() : null,
                VlOperaciones = SiifDecimalNormalizer.SafeExtractDecimal(cdp, "ValorOperaciones"),
                VlActual = SiifDecimalNormalizer.SafeExtractDecimal(cdp, "ValorActual"),
                SaldoPorComp = SiifDecimalNormalizer.SafeExtractDecimal(cdp, "SaldoporComp"),
                VlBloqueado = SiifDecimalNormalizer.SafeExtractDecimal(cdp, "ValorBloqueado"),
                ListaCompromiso = cdp.TryGetProperty("ListaCompromisos", out var prop22) && prop22.ValueKind != JsonValueKind.Null ? prop22.GetString() : null,
                ListCuentasXpagar = cdp.TryGetProperty("ListaCuentasPorPagar", out var prop23) && prop23.ValueKind != JsonValueKind.Null ? prop23.GetString() : null,
                ListaObligacion = cdp.TryGetProperty("ListaObligaciones", out var prop24) && prop24.ValueKind != JsonValueKind.Null ? prop24.GetString() : null,
                ListaOrdenDePago = cdp.TryGetProperty("ListaOrdenDePago", out var prop25) && prop25.ValueKind != JsonValueKind.Null ? prop25.GetString() : null,
                ListaReintegro = cdp.TryGetProperty("ListaReintegro", out var prop26) && prop26.ValueKind != JsonValueKind.Null ? prop26.GetString() : null,
                VlInicial = cdp.TryGetProperty("ValorInicial", out var prop27) && prop27.ValueKind == JsonValueKind.Number ? Math.Round(prop27.GetDecimal(), 2, MidpointRounding.AwayFromZero) : 0,
                FechaActualiza = DateTime.Now
                // FechaCarga, DescSubUnidad y AnioVigencia eliminados de la BD
            };
        }
    }
}
