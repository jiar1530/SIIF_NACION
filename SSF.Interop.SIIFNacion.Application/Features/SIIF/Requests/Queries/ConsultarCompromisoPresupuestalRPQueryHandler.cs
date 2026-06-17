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
using SSF.Interop.SIIFNacion.Application.Contracts.Persistence;
using SSF.Interop.SIIFNacion.Application.DTOs.Common;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Common;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Contracts;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Response;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Response.Contracts;
using SSF.Interop.SIIFNacion.Domain.Cdp;
using SSF.Interop.SIIFNacion.Application.Exceptions;

namespace SSF.Interop.SIIFNacion.Application.Features.SIIF.Requests.Queries
{
    public sealed class ConsultarCompromisoPresupuestalRPQueryHandler
        : IRequestHandler<ConsultarCompromisoPresupuestalRPQuery, OperacionSiifResponseDto<ConsultarCompromisoResponseDto>>
    {
        private readonly ISiifBudgetService _siifBudgetService;
        private readonly ICdpCompromisoRepository _repository;
        private readonly IDynCompromisoRepository _dynRepository;
        private readonly IDynCompromPaginRepository _paginRepository;
        private readonly IAuditoriaLogger _audit;

        public ConsultarCompromisoPresupuestalRPQueryHandler(
            ISiifBudgetService siifBudgetService,
            ICdpCompromisoRepository repository,
            IDynCompromisoRepository dynRepository,
            IDynCompromPaginRepository paginRepository,
            IAuditoriaLogger audit)
        {
            _siifBudgetService = siifBudgetService;
            _repository        = repository;
            _dynRepository     = dynRepository;
            _paginRepository   = paginRepository;
            _audit             = audit;
        }

        public async Task<OperacionSiifResponseDto<ConsultarCompromisoResponseDto>> Handle(
            ConsultarCompromisoPresupuestalRPQuery request,
            CancellationToken cancellationToken)
        {
            var persistencia = PersistenciaOperacionDto.Vacio();
            var idTramite = Guid.NewGuid().ToString();
            var usuario   = request.LoginUsuarioSiifHeader;
            var totalSw   = Stopwatch.StartNew();

            await _audit.InfoAsync(
                idTramite,
                SiifPuntoDeControl.InicioFlujo,
                $"Inicio consulta CompromisoPresupuestalRP. Pci={request.Pci}, CodCompromiso={request.CodCompromisoPptalGastos}, Vigencia={request.Vigencia}.",
                peticion: null, respuesta: null, tiempoRq: null, tiempoRs: null,
                estadoFinal: null, nmUserUpdate: usuario, cancellationToken);

            List<int> codigosAProcesar = new List<int>();

            if (request.CodCompromisoPptalGastos == 0)
            {
                var codigosUnicos = await _paginRepository.ObtenerRpModificadosDesdeAsync(DateTime.Today, cancellationToken);
                codigosAProcesar = codigosUnicos.Select(c => (int)c).Where(c => c > 0).ToList();

                if (codigosAProcesar.Count == 0)
                {
                    throw new BadRequestException("No hay códigos de compromiso presupuestal registrados en DYNTBLCOMPROMPAGIN para el día de hoy.");
                }
            }
            else
            {
                codigosAProcesar.Add(request.CodCompromisoPptalGastos);
            }

            await _audit.InfoAsync(
                idTramite,
                SiifPuntoDeControl.InicioFlujo,
                $"Se procesarán {codigosAProcesar.Count} compromisos en bucle.",
                peticion: null, respuesta: null, tiempoRq: null, tiempoRs: null,
                estadoFinal: null, nmUserUpdate: usuario, cancellationToken);

            ConsultarCompromisoResponseDto? ultimoResponse = null;

            foreach (var codCompromiso in codigosAProcesar)
            {
                var headers = new SiifRequestHeaderDto
                {
                    CodPci           = request.CodPciHeader,
                    LoginUsuarioSiif = request.LoginUsuarioSiifHeader,
                    Consecutivo      = request.ConsecutivoHeader,
                    Hash             = request.HashHeader
                };

                var body = new ConsultarCompromisoRequestDto
                {
                    Pci                      = request.Pci,
                    CodCompromisoPptalGastos = codCompromiso,
                    Vigencia                 = request.Vigencia
                };

                await _audit.InfoAsync(
                    idTramite,
                    SiifPuntoDeControl.EnvioRequestSiif,
                    $"Enviando request a SIIF ConsultarCompromisoPptalAsync para CodCompromiso={codCompromiso}.",
                    peticion: JsonSerializer.Serialize(body), respuesta: null,
                    tiempoRq: null, tiempoRs: null, estadoFinal: null,
                    nmUserUpdate: usuario, cancellationToken);

                ConsultarCompromisoResponseDto response;
                var siifSw = Stopwatch.StartNew();

                try
                {
                    response = await _siifBudgetService.ConsultarCompromisoPptalAsync(body, headers, cancellationToken);
                    siifSw.Stop();
                }
                catch (Exception ex)
                {
                    siifSw.Stop();
                    await _audit.ErrorAsync(
                        idTramite,
                        SiifPuntoDeControl.FinError,
                        $"Error al llamar ConsultarCompromisoPptalAsync para CodCompromiso={codCompromiso}. {ex.Message}",
                        peticion: JsonSerializer.Serialize(body), respuesta: null,
                        tiempoRq: null, tiempoRs: $"{siifSw.ElapsedMilliseconds} ms",
                        estadoFinal: SiifAuditoriaEstadoFinal.Fallido,
                        nmUserUpdate: usuario, exception: ex, cancellationToken);

                    if (codigosAProcesar.Count == 1)
                        throw;
                    
                    continue;
                }

                await _audit.InfoAsync(
                    idTramite,
                    SiifPuntoDeControl.RespuestaSiifRecibida,
                    $"Respuesta recibida de SIIF para CodCompromiso={codCompromiso}. Codigo={response?.Codigo}, esNull={response is null}.",
                    peticion: null, respuesta: null,
                    tiempoRq: null, tiempoRs: $"{siifSw.ElapsedMilliseconds} ms",
                    estadoFinal: null, nmUserUpdate: usuario, cancellationToken);

                if (response is null || response.Codigo <= 0)
                {
                    await _audit.WarnAsync(
                        idTramite,
                        SiifPuntoDeControl.ValidacionRespuesta,
                        $"SIIF devolvió respuesta vacía o sin código para CodCompromiso={codCompromiso}. No se persiste.",
                        peticion: null, respuesta: null, tiempoRq: null,
                        tiempoRs: null,
                        estadoFinal: SiifAuditoriaEstadoFinal.Parcial,
                        nmUserUpdate: usuario, cancellationToken);

                    if (codigosAProcesar.Count == 1)
                        ultimoResponse = response ?? new ConsultarCompromisoResponseDto();
                    
                    continue;
                }

                await _audit.InfoAsync(
                    idTramite,
                    SiifPuntoDeControl.ValidacionRespuesta,
                    $"Compromiso validado. Codigo={response.Codigo}, ValorInicial={response.ValorInicial}, Vigencia={response.Vigencia}.",
                    peticion: null, respuesta: null, tiempoRq: null, tiempoRs: null,
                    estadoFinal: null, nmUserUpdate: usuario, cancellationToken);

                var ahora     = DateTime.Now;
                // decimal — tipo cambiado de long para alinear con numeric(28,12) en BD
                var bnCreated = (decimal)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                response.Vigencia = response.FechaRegistro.Year.ToString();

                if (response.ListadoPlanesPagoRaw is null)
                    response.ListadoPlanesPagoRaw = new List<PlanPagoDto>();

                var swLegacy   = Stopwatch.StartNew();
                bool legacyExiste = await _repository.ExistsAsync(response.Codigo, cancellationToken);
                swLegacy.Stop();

                if (!legacyExiste)
                {
                    try
                    {
                        await _repository.ResetIdentityIfEmpty();

                        var nuevoComp = new DynTblCCompPtal
                        {
                            Oid             = Guid.NewGuid().ToString("N").ToUpperInvariant(),
                            NrVersion       = 1,
                            BnCreated       = bnCreated,
                            FgEnabled       = 1,
                            FgSystem        = 0,
                            BnUpdated       = 0,
                            IdCompromiso    = response.Codigo,
                            VigenciaNm     = response.Vigencia,
                            FechaRegistro   = response.FechaRegistro,
                            Estado          = response.Estado,
                            CodCdp          = response.CodigoCdp,
                            FechaCdp        = response.FechaCdp,
                            CodMoneda       = response.CodigoMoneda,
                            NmMoneda        = response.NombreMoneda,
                            ValorTasa       = Math.Round(response.ValorTasa, 2, MidpointRounding.AwayFromZero),
                            Descripcion     = response.Descripcion,
                            Objeto          = response.Objeto,
                            ValorInicial    = Math.Round(response.ValorInicial, 2, MidpointRounding.AwayFromZero),
                            VlIniOriMoneda  = Math.Round(response.ValorInicialOriginalMoneda, 2, MidpointRounding.AwayFromZero),
                            VlTOperacion    = Math.Round(response.ValorTotalOperacion, 2, MidpointRounding.AwayFromZero),
                            ValorActual     = Math.Round(response.ValorActual, 2, MidpointRounding.AwayFromZero),
                            SaldoXObligar   = Math.Round(response.SaldoPorObligar, 2, MidpointRounding.AwayFromZero),
                            SaldoMoneda     = Math.Round(response.SaldoMoneda, 2, MidpointRounding.AwayFromZero),
                            TtDocumento     = response.Tercero?.TipoDocumento,
                            TnDocumento     = response.Tercero?.NumeroDocumento,
                            TerceroNm       = response.Tercero?.Nombre,
                            MedioPago       = response.MedioPago,
                            CuentaNn        = response.DetalleCuentaBancaria?.Numero,
                            CuentaEntFinan  = response.DetalleCuentaBancaria?.EntidadFinanciera,
                            CuentaTipo      = response.DetalleCuentaBancaria?.TipoCuenta,
                            CuentaEstado    = response.DetalleCuentaBancaria?.Estado,
                            OrdenadorTDoc   = response.DetalleOrdenadorGasto?.TipoDocumento,
                            OrdenadorNDoc   = response.DetalleOrdenadorGasto?.NumeroDocumento,
                            OrdenadorNm     = response.DetalleOrdenadorGasto?.Nombre,
                            OrdenadorConsec = response.DetalleOrdenadorGasto?.Consecutivo,
                            OrdenadorCodCar = response.DetalleOrdenadorGasto?.CodigoCargo,
                            OrdenadorNmCarg = response.DetalleOrdenadorGasto?.NombreCargo,
                            NnDocSoporte    = response.DatosAdministrativos?.NumeroDocumentoSoporte,
                            TDocSoporte     = response.DatosAdministrativos?.TipoDocumentoSoporte,
                            // datetime en BD 4.0
                            DtDocSoporte    = response.DatosAdministrativos?.Fecha,
                            CajaMenor       = response.CajaMenor?.ToString(),
                            FechaCarga      = ahora,
                            Items = response.ListadoItemsAfectacion.Select(x => new DynTblListItemsAfe
                            {
                                Oid           = Guid.NewGuid().ToString("N").ToUpperInvariant(),
                                NrVersion     = 1,
                                BnCreated     = bnCreated,
                                FgEnabled     = 1,
                                FgSystem      = 0,
                                BnUpdated     = 0,
                                IdCompromiso  = response.Codigo,
                                CodDepAfecta  = x.CodigoDependenciaAfectacion,
                                NmDepAfecta   = x.NombreDependenciaAfectacion,
                                CodPGasto     = x.CodigoPosicionGasto,
                                NmPGasto      = x.NombrePosicionGasto,
                                CodFFinan     = x.CodigoFuenteFinanciacion,
                                NmFFinan      = x.NombreFuenteFinanciacion,
                                CodRP         = x.CodigoRecursoPresupuestal,
                                NmRP          = x.NombreRecursoPresupuestal,
                                CodSFondo     = x.CodigoSituacionFondos,
                                NmSFondo      = x.NombreSituacionFondos,
                                VlInicial     = x.ValorInicial,
                                VlOperaciones = x.ValorOperaciones,
                                VlActual      = x.ValorActual,
                                Saldo         = x.Saldo,
                                FechaCarga    = ahora,
                            }).ToList(),
                            PlanesPago = response.ListadoPlanesPago.Select(x => new CdpCompromisoPlanPago
                            {
                                FechaPago       = x.FechaPago,
                                coddepafepac    = x.CodigoDependenciaAfectacionPAC,
                                nmdepafepac     = x.NombreDependenciaAfectacionPAC,
                                codposipac      = x.CodigoPosicionCatalogoPAC,
                                nmposipac       = x.NombrePosicionCatalogoPAC,
                                Valor           = x.Valor,
                                SaldoPorObligar = x.SaldoPorObligar,
                                codlineapago    = x.CodigoLineaPago,
                                nmlineapago     = x.NombreLineaPago
                            }).ToList()
                        };

                        var swSaveLegacy = Stopwatch.StartNew();
                        await _repository.SaveAsync(nuevoComp, cancellationToken);
                        swSaveLegacy.Stop();

                        await _audit.InfoAsync(
                            idTramite,
                            SiifPuntoDeControl.InsercionBd,
                            $"Tabla legacy (tblccompptal) guardada OK para CodCompromiso={codCompromiso}.",
                            peticion: null, respuesta: null, tiempoRq: null,
                            tiempoRs: $"{swSaveLegacy.ElapsedMilliseconds} ms",
                            estadoFinal: null, nmUserUpdate: usuario, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        await _audit.ErrorAsync(
                            idTramite,
                            SiifPuntoDeControl.FinError,
                            $"Fallo al guardar tabla legacy (tblccompptal). IdCompromiso={response.Codigo}. {ex.Message}",
                            peticion: null, respuesta: null, tiempoRq: null,
                            tiempoRs: null,
                            estadoFinal: SiifAuditoriaEstadoFinal.Fallido,
                            nmUserUpdate: usuario, exception: ex, cancellationToken);

                        if (codigosAProcesar.Count == 1)
                            throw;
                        
                        continue;
                    }
                }
                else
                {
                    await _audit.InfoAsync(
                        idTramite,
                        SiifPuntoDeControl.ActualizacionBd,
                        $"IdCompromiso={response.Codigo} ya existe en tabla legacy. Se omite inserción.",
                        peticion: null, respuesta: null, tiempoRq: null,
                        tiempoRs: null,
                        estadoFinal: null, nmUserUpdate: usuario, cancellationToken);
                }

                var dynComp = new DynTblCCompPtal
                {
                    Oid             = Guid.NewGuid().ToString("N").ToUpperInvariant(),
                    NrVersion       = 1,
                    BnCreated       = bnCreated,
                    FgEnabled       = 1,
                    FgSystem        = 0,
                    BnUpdated       = 0,
                    IdCompromiso    = response.Codigo,
                    VigenciaNm      = response.Vigencia,
                    FechaRegistro   = response.FechaRegistro,
                    Estado          = response.Estado,
                    CodCdp          = response.CodigoCdp,
                    FechaCdp        = response.FechaCdp,
                    CodMoneda       = response.CodigoMoneda,
                    NmMoneda        = response.NombreMoneda,
                    ValorTasa       = response.ValorTasa,
                    Descripcion     = response.Descripcion,
                    Objeto          = response.Objeto,
                    ValorInicial    = response.ValorInicial,
                    VlIniOriMoneda  = response.ValorInicialOriginalMoneda,
                    VlTOperacion    = response.ValorTotalOperacion,
                    ValorActual     = response.ValorActual,
                    SaldoXObligar   = response.SaldoPorObligar,
                    SaldoMoneda     = response.SaldoMoneda,
                    TtDocumento     = response.Tercero?.TipoDocumento,
                    TnDocumento     = response.Tercero?.NumeroDocumento,
                    TerceroNm       = response.Tercero?.Nombre,
                    MedioPago       = response.MedioPago,
                    CuentaNn        = response.DetalleCuentaBancaria?.Numero,
                    CuentaEntFinan  = response.DetalleCuentaBancaria?.EntidadFinanciera,
                    CuentaTipo      = response.DetalleCuentaBancaria?.TipoCuenta,
                    CuentaEstado    = response.DetalleCuentaBancaria?.Estado,
                    OrdenadorTDoc   = response.DetalleOrdenadorGasto?.TipoDocumento,
                    OrdenadorNDoc   = response.DetalleOrdenadorGasto?.NumeroDocumento,
                    OrdenadorNm     = response.DetalleOrdenadorGasto?.Nombre,
                    OrdenadorConsec = response.DetalleOrdenadorGasto?.Consecutivo,
                    OrdenadorCodCar = response.DetalleOrdenadorGasto?.CodigoCargo,
                    OrdenadorNmCarg = response.DetalleOrdenadorGasto?.NombreCargo,
                    NnDocSoporte    = response.DatosAdministrativos?.NumeroDocumentoSoporte,
                    TDocSoporte     = response.DatosAdministrativos?.TipoDocumentoSoporte,
                    // datetime en BD 4.0
                    DtDocSoporte    = response.DatosAdministrativos?.Fecha,
                    CajaMenor       = response.CajaMenor?.ToString(),
                    FechaCarga      = ahora,
                    FechaActualiza  = ahora,
                    Items = response.ListadoItemsAfectacion.Select(x => new DynTblListItemsAfe
                    {
                        Oid           = Guid.NewGuid().ToString("N").ToUpperInvariant(),
                        NrVersion     = 1,
                        BnCreated     = bnCreated,
                        FgEnabled     = 1,
                        FgSystem      = 0,
                        BnUpdated     = 0,
                        IdCompromiso  = response.Codigo,
                        CodDepAfecta  = x.CodigoDependenciaAfectacion,
                        NmDepAfecta   = x.NombreDependenciaAfectacion,
                        CodPGasto     = x.CodigoPosicionGasto,
                        NmPGasto      = x.NombrePosicionGasto,
                        CodFFinan     = x.CodigoFuenteFinanciacion,
                        NmFFinan      = x.NombreFuenteFinanciacion,
                        CodRP         = x.CodigoRecursoPresupuestal,
                        NmRP          = x.NombreRecursoPresupuestal,
                        CodSFondo     = x.CodigoSituacionFondos,
                        NmSFondo      = x.NombreSituacionFondos,
                        VlInicial     = x.ValorInicial,
                        VlOperaciones = x.ValorOperaciones,
                        VlActual      = x.ValorActual,
                        Saldo         = x.Saldo,
                        // datetime en BD 4.0
                        FechaCarga    = ahora,
                    }).ToList()
                };

                try
                {
                    // Si ya existe, borrar primero (ítems + padre) para luego re-insertar limpio
                    bool yaExiste = await _dynRepository.ExistsAsync(response.Codigo, cancellationToken);
                    if (yaExiste)
                    {
                        await _dynRepository.DeleteByIdCompromisoAsync(response.Codigo, cancellationToken);
                    }

                    var swDynSave = Stopwatch.StartNew();
                    await _dynRepository.SaveAsync(dynComp, cancellationToken);
                    swDynSave.Stop();
                    persistencia.RegistrosInsertados += 1 + (dynComp.Items?.Count ?? 0);

                    await _audit.InfoAsync(
                        idTramite,
                        SiifPuntoDeControl.InsercionBd,
                        $"Tablas producción (DYNTBLCCOMPPTAL + DYNTBLLISTITEMSAFE) guardadas OK para CodCompromiso={codCompromiso}.",
                        peticion: null, respuesta: null, tiempoRq: null,
                        tiempoRs: $"{swDynSave.ElapsedMilliseconds} ms",
                        estadoFinal: null, nmUserUpdate: usuario, cancellationToken);
                }
                catch (Exception ex)
                {
                    await _audit.ErrorAsync(
                        idTramite,
                        SiifPuntoDeControl.FinError,
                        $"Fallo DYN SaveAsync. IdCompromiso={response.Codigo}. Inner: {ex.InnerException?.Message ?? ex.Message}",
                        peticion: null, respuesta: null, tiempoRq: null,
                        tiempoRs: null,
                        estadoFinal: SiifAuditoriaEstadoFinal.Fallido,
                        nmUserUpdate: usuario, exception: ex, cancellationToken);

                    if (codigosAProcesar.Count == 1)
                        throw;

                    continue;
                }

                ultimoResponse = response;
            }

            totalSw.Stop();

            await _audit.InfoAsync(
                idTramite,
                SiifPuntoDeControl.FinExitoso,
                $"Fin bucle consulta CompromisoPresupuestalRP exitoso. Procesados {codigosAProcesar.Count} compromisos, msTotal={totalSw.ElapsedMilliseconds}.",
                peticion: null, respuesta: null, tiempoRq: null,
                tiempoRs: $"{totalSw.ElapsedMilliseconds} ms",
                estadoFinal: SiifAuditoriaEstadoFinal.Exitoso,
                nmUserUpdate: usuario, cancellationToken);

            return new OperacionSiifResponseDto<ConsultarCompromisoResponseDto>
            {
                Siif = ultimoResponse ?? new ConsultarCompromisoResponseDto(),
                Persistencia = persistencia
            };
        }
    }
}
