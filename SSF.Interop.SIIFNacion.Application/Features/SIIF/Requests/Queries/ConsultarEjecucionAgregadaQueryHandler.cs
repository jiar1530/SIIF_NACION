using MediatR;
using System;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SSF.Interop.SIIFNacion.Application.Common.Auditoria;
using SSF.Interop.SIIFNacion.Application.Common.Interfaces.ExternalServices.SIIF;
using SSF.Interop.SIIFNacion.Application.Contracts.Persistence;
using SSF.Interop.SIIFNacion.Application.DTOs.Common;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Common;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Contracts;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Response.Contracts;
using SSF.Interop.SIIFNacion.Domain.Siif;

namespace SSF.Interop.SIIFNacion.Application.Features.SIIF.Requests.Queries
{
    public sealed class ConsultarEjecucionAgregadaQueryHandler
        : IRequestHandler<ConsultarEjecucionAgregadaQuery, OperacionSiifResponseDto<ConsultarEjecucionAgregadaResponseDto>>
    {
        private readonly ISiifBudgetService _siifBudgetService;
        private readonly IEjecucionAgregadaRepository _ejecucionRepository;
        private readonly IAuditoriaLogger _audit;

        public ConsultarEjecucionAgregadaQueryHandler(
            ISiifBudgetService siifBudgetService,
            IEjecucionAgregadaRepository ejecucionRepository,
            IAuditoriaLogger audit)
        {
            _siifBudgetService = siifBudgetService;
            _ejecucionRepository = ejecucionRepository;
            _audit = audit;
        }

        public async Task<OperacionSiifResponseDto<ConsultarEjecucionAgregadaResponseDto>> Handle(
            ConsultarEjecucionAgregadaQuery request,
            CancellationToken cancellationToken)
        {
            var persistencia = PersistenciaOperacionDto.Vacio();
            var idTramite = Guid.NewGuid().ToString();
            var usuario = request.LoginUsuarioSiifHeader;
            var totalSw = Stopwatch.StartNew();

            await _audit.InfoAsync(
                idTramite,
                SiifPuntoDeControl.InicioFlujo,
                $"Inicio consultar-ejecucion-agregada. IdentificacionPCI={request.IdentificacionPCI}, AnioFiscal={request.AnioFiscal}, Mes={request.Mes}, TipoReporte={request.TipoReporte}.",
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

            var body = new ConsultarEjecucionAgregadaRequestDto
            {
                IdentificacionPCI = request.IdentificacionPCI,
                NivelInstitucional = request.NivelInstitucional,
                ValorInstitucional = request.ValorInstitucional,
                AnioFiscal = request.AnioFiscal,
                Mes = request.Mes,
                TipoReporte = request.TipoReporte,
                Vigencia = request.Vigencia,
                NivelNormativo = request.NivelNormativo,
                PosicionGastos = request.PosicionGastos,
                Usuario = request.Usuario
            };

            var response = await _siifBudgetService.ConsultarEjecucionAgregadaAsync(
                body, headers, cancellationToken);

            var swMap = Stopwatch.StartNew();
            var registrosCount = 0;
            if (response.Data.ValueKind == JsonValueKind.Object)
            {
                JsonElement dataEl = default;
                bool tieneData = response.Data.TryGetProperty("data", out dataEl) ||
                                 response.Data.TryGetProperty("Data", out dataEl);

                if (tieneData && dataEl.ValueKind == JsonValueKind.Array)
                {
                    var registros = MapearDesdeDataArray(dataEl, request.AnioFiscal);
                    if (registros.Any())
                    {
                        registrosCount = registros.Count;
                        swMap.Stop();

                        var swDelete = Stopwatch.StartNew();
                        await _ejecucionRepository.DeleteByAnioFiscalAsync(request.AnioFiscal, cancellationToken);
                        swDelete.Stop();

                        var swDb = Stopwatch.StartNew();
                        await _ejecucionRepository.SaveRangeAsync(registros, cancellationToken);
                        swDb.Stop();
                        persistencia.RegistrosInsertados = registrosCount;
                    }
                }
            }
            swMap.Stop();

            totalSw.Stop();
            
            return new OperacionSiifResponseDto<ConsultarEjecucionAgregadaResponseDto>
            {
                Siif = response,
                Persistencia = persistencia
            };
        }

        private static System.Collections.Generic.List<SiifEjecucionAgregada> MapearDesdeDataArray(JsonElement dataArray, int anioFiscal)
        {
            var lista = new System.Collections.Generic.List<SiifEjecucionAgregada>();
            var ahora = DateTime.UtcNow;

            foreach (var dataItem in dataArray.EnumerateArray())
            {
                JsonElement pLista = default;
                bool tieneLista = dataItem.TryGetProperty("pLista", out pLista) ||
                                  dataItem.TryGetProperty("PLista", out pLista);

                if (!tieneLista || pLista.ValueKind != JsonValueKind.Array)
                    continue;

                foreach (var item in pLista.EnumerateArray())
                {
                    if (!IsPciMatch(item))
                        continue;

                    var entidad = new SiifEjecucionAgregada
                    {
                        Oid        = Guid.NewGuid().ToString("N").ToUpperInvariant(),
                        NrVersion  = 1,
                        BnCreated  = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        FgEnabled  = 1,
                        FgSystem   = 0,
                        BnUpdated  = 0,
                        FechaCarga = DateTime.Now,
                        AnioFiscal = anioFiscal,
                        FechaActualiza = DateTime.Now
                    };

                    if (item.TryGetProperty("CodPosicionGasto", out var cpg))
                        entidad.PosicionGasto = cpg.GetString();
                    if (item.TryGetProperty("PosicionGasto", out var pgd))
                        entidad.DesPosGasto = pgd.GetString();
                    if (item.TryGetProperty("IdentificacionPCI", out var ipci))
                        entidad.CodPci = ipci.GetString();
                    if (item.TryGetProperty("DescripcionPCI", out var dpci))
                        entidad.DesPci = dpci.GetString();
                    if (item.TryGetProperty("Periodo", out var per))
                        entidad.Periodo = per.GetString();
                    if (item.TryGetProperty("SituacionFondos", out var sf))
                        entidad.SituacionFondos = sf.GetString();
                    if (item.TryGetProperty("FuenteFinanciacion", out var ff))
                        entidad.FuenteFinancia = ff.GetString();
                    if (item.TryGetProperty("RecursoPresupuestal", out var rp))
                        entidad.RecursoPptal = rp.GetString();

                    if (item.TryGetProperty("ApropiacionInicial", out var ai) && ai.ValueKind == JsonValueKind.Number)
                        entidad.ApropiacionInicial = ai.GetDecimal();
                    if (item.TryGetProperty("ApropiacionAdicionada", out var aa) && aa.ValueKind == JsonValueKind.Number)
                        entidad.ApropiacionAdicionada = aa.GetDecimal();
                    if (item.TryGetProperty("ApropiacionReducida", out var ar) && ar.ValueKind == JsonValueKind.Number)
                        entidad.ApropiacionReducida = ar.GetDecimal();
                    if (item.TryGetProperty("ApropiacionVigente", out var av) && av.ValueKind == JsonValueKind.Number)
                        entidad.ApropiacionVigente = av.GetDecimal();
                    if (item.TryGetProperty("ApropiacionBloqueada", out var ab) && ab.ValueKind == JsonValueKind.Number)
                        entidad.ApropiacionBloqueada = ab.GetDecimal();
                    if (item.TryGetProperty("ApropiacionDisponible", out var ad) && ad.ValueKind == JsonValueKind.Number)
                        entidad.ApropiacionDisponible = ad.GetDecimal();
                    if (item.TryGetProperty("ValorCDP", out var vcdp) && vcdp.ValueKind == JsonValueKind.Number)
                        entidad.VlCdp = vcdp.GetDecimal();
                    if (item.TryGetProperty("ValorCompromiso", out var vcomp) && vcomp.ValueKind == JsonValueKind.Number)
                        entidad.VlCompromiso = vcomp.GetDecimal();
                    if (item.TryGetProperty("ValorObligacion", out var vobl) && vobl.ValueKind == JsonValueKind.Number)
                        entidad.VlObligacion = vobl.GetDecimal();
                    if (item.TryGetProperty("ValorOrdenPago", out var vop) && vop.ValueKind == JsonValueKind.Number)
                        entidad.VlOrdenPago = vop.GetDecimal();
                    if (item.TryGetProperty("ValorPago", out var vp) && vp.ValueKind == JsonValueKind.Number)
                        entidad.VlPago = vp.GetDecimal();

                    lista.Add(entidad);
                }
            }
            return lista;
        }

        private static bool IsPciMatch(JsonElement item)
        {
            foreach (var propName in new[] { "IdentificacionPCI", "CodigoPCIConexion", "CodigoPCI", "Pci", "CodigoSubunidad" })
            {
                if (item.TryGetProperty(propName, out var prop) && prop.ValueKind == JsonValueKind.String)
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
    }
}
