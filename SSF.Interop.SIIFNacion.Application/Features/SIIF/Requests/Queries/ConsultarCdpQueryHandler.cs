using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using SSF.Interop.SIIFNacion.Application.Common.Interfaces.ExternalServices.SIIF;
using SSF.Interop.SIIFNacion.Application.Contracts.Persistence;
using SSF.Interop.SIIFNacion.Application.DTOs.Common;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Common;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Contracts;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Response.Contracts;
using SSF.Interop.SIIFNacion.Domain.Cdp;

namespace SSF.Interop.SIIFNacion.Application.Features.SIIF.Requests.Queries
{
    /// <summary>
    /// Consulta CDP en SIIF por cada <c>NNSOLICITUDCDP</c> activo y distinto en <c>DYNTBLCDPPAGINADO</c>,
    /// y persiste la expedición en tablas de detalle CDP cuando la respuesta trae <c>expedicionCDPSal</c>.
    /// </summary>
    public sealed class ConsultarCdpQueryHandler : IRequestHandler<ConsultarCdpQuery, OperacionSiifResponseDto<ConsultarCdpResponseDto>>
    {
        // Cliente HTTP de alto nivel hacia endpoints presupuestales SIIF (token inyectado por handlers delegados).
        private readonly ISiifBudgetService _siifBudgetService;

        // Abstracción de persistencia para tablas de detalle CDP expedido (cabecera + ítems).
        private readonly ICdpRepository _cdpRepository;

        // Origen de solicitudes activas: tabla DYNTBLCDPPAGINADO (streaming DISTINCT).
        private readonly ICdpPaginadoRepository _cdpPaginadoRepository;

        public ConsultarCdpQueryHandler(
            ISiifBudgetService siifBudgetService,
            ICdpRepository cdpRepository,
            ICdpPaginadoRepository cdpPaginadoRepository)
        {
            _siifBudgetService = siifBudgetService;
            _cdpRepository = cdpRepository;
            _cdpPaginadoRepository = cdpPaginadoRepository;
        }

        public async Task<OperacionSiifResponseDto<ConsultarCdpResponseDto>> Handle(ConsultarCdpQuery request, CancellationToken cancellationToken)
        {
            // Contadores agregados de toda la ejecución (varias llamadas SIIF en un solo Handle).
            var persistencia = PersistenciaOperacionDto.Vacio();

            // Cabeceras SIIF reutilizadas en cada invocación del bucle (mismo ciclo MediatR / Worker).
            var headers = new SiifRequestHeaderDto
            {
                CodPci = request.CodPciHeader,
                LoginUsuarioSiif = request.LoginUsuarioSiifHeader,
                Consecutivo = request.ConsecutivoHeader,
                Hash = request.HashHeader
            };

            // Filtro opcional sobre CODPCICONEXION; si IdentificacionPCI viene vacío, procesa todos los PCI activos.
            var codPciFiltro = string.IsNullOrWhiteSpace(request.IdentificacionPCI)
                ? null
                : request.IdentificacionPCI.Trim();

            // Última respuesta SIIF exitosa (referencia para el wrapper de salida).
            ConsultarCdpResponseDto? ultimaRespuesta = null;

            // Lectura en streaming: DISTINCT NNSOLICITUDCDP con FGENABLED=1 sin cargar la tabla completa en RAM.
            await foreach (var nnSolicitud in _cdpPaginadoRepository.EnumerateDistinctNnSolicitudCdpActivosAsync(
                codPciFiltro,
                cancellationToken))
            {
                // Permite cancelar entre solicitudes (apagado del Worker o timeout del host).
                cancellationToken.ThrowIfCancellationRequested();

                // Cuerpo SIIF: CodSolCDP proviene del valor numérico de la fila paginada.
                var body = new ConsultarCdpRequestDto
                {
                    IdentificacionPCI = request.IdentificacionPCI,
                    ConsecutivoCDP = FormatCodSolCdp(nnSolicitud)
                };

                try
                {
                    // Una petición HTTP por solicitud; las llamadas son secuenciales para no saturar SIIF.
                    var response = await _siifBudgetService.ConsultarCdpAsync(body, headers, cancellationToken);
                    ultimaRespuesta = response;

                    // Persiste cabecera + ítems solo si existe expedicionCDPSal en el JSON de respuesta.
                    var insertados = await TryPersistirExpedicionAsync(response, cancellationToken);
                    if (insertados > 0)
                        persistencia.RegistrosInsertados += insertados;
                    else
                        // Respuesta sin expedición utilizable o JSON vacío: no es error fatal del lote.
                        persistencia.RegistrosOmitidos++;
                }
                catch
                {
                    // Fallo de red/SIIF en una solicitud: se continúa con las demás (procesamiento tolerante).
                    persistencia.RegistrosOmitidos++;
                }
            }

            // Wrapper estándar del proyecto: payload SIIF + resumen de persistencia del lote.
            return new OperacionSiifResponseDto<ConsultarCdpResponseDto>
            {
                // ultimaRespuesta.Data ya viene clonado desde SiifClientBase; si no hubo llamadas SIIF,
                // devolver {} clonado evita serializar un JsonElement en estado Undefined.
                Siif = ultimaRespuesta ?? CrearRespuestaSiifVacia(),
                Persistencia = persistencia
            };
        }

        private static ConsultarCdpResponseDto CrearRespuestaSiifVacia()
        {
            using var doc = JsonDocument.Parse("{}");
            return new ConsultarCdpResponseDto { Data = doc.RootElement.Clone() };
        }

        /// <summary>
        /// Extrae <c>expedicionCDPSal</c> de la respuesta SIIF y persiste cabecera e ítems si aplica.
        /// </summary>
        /// <returns>Cantidad de filas insertadas reportada por el repositorio (0 si no hubo expedición).</returns>
        private async Task<int> TryPersistirExpedicionAsync(
            ConsultarCdpResponseDto response,
            CancellationToken cancellationToken)
        {
            // Raíz JSON devuelta por SIIF (puede incluir State, Data, mensajes, etc., según servicio).
            var data = response.Data;
            if (data.ValueKind == JsonValueKind.Undefined || data.ValueKind == JsonValueKind.Null)
                return 0;

            // Desempaquetado inteligente si la respuesta viene envuelta en Data/data.
            if (data.ValueKind == JsonValueKind.Object)
            {
                if (data.TryGetProperty("Data", out var innerData) && innerData.ValueKind == JsonValueKind.Object)
                    data = innerData;
                else if (data.TryGetProperty("data", out var innerDataLower) && innerDataLower.ValueKind == JsonValueKind.Object)
                    data = innerDataLower;
            }

            // El contrato funcional espera el objeto expedición bajo la propiedad "expedicionCDPSal".
            if (!data.TryGetProperty("expedicionCDPSal", out JsonElement expedicion))
                return 0;

            // Timestamp de negocio único para todas las filas insertadas en esta respuesta.
            var ahora = DateTime.UtcNow;

            // BNCREATED en modelo Gestordoc: milisegundos Unix (alineado a otros handlers).
            var bnCreated = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            // Campos escalares de la cabecera de expedición (nombres JSON fijados por SIIF).
            var codSolCdp = ParseMonedaSiif(GetString(expedicion, "CodSolCDP"));
            var consecutivo = ParseMonedaSiif(GetString(expedicion, "Consecutivo"));

            // Fecha opcional en SIIF: si no viene o es null, dejamos null en entidad.
            var fechaRegistrada = expedicion.TryGetProperty("FechaRegistrada", out var fr) && fr.ValueKind != JsonValueKind.Null
                ? fr.GetDateTime()
                : (DateTime?)null;

            var codAutoBys = ParseMonedaSiif(GetString(expedicion, "CodAutorizacionByS"));

            // Entidad de cabecera (una fila por consulta exitosa con expedición).
            var cabecera = new CdpExpedido
            {
                Oid = Guid.NewGuid().ToString("N"),
                NrVersion = 1,
                BnCreated = bnCreated,
                FgEnabled = 1,
                IdCdpDetalle = codSolCdp,
                NnSolicitudCdp = codSolCdp,
                Consecutivo = consecutivo,
                FechaRegistrada = fechaRegistrada,
                Estado = expedicion.GetProperty("Estado").GetString(),
                CodAutoBys = codAutoBys,
                TipoSolCdp = expedicion.GetProperty("TipoSolCDP").GetString(),
                Descripcion = expedicion.GetProperty("Descripcion").GetString(),
                VlSaldoCerNc = ParseMonedaSiif(GetString(expedicion, "SaldoCertificadoNC")),
                VlTotal = ParseMonedaSiif(GetString(expedicion, "Valortotal")),
                FechaDeCarga = ahora
            };

            // Lista de ítems presupuestales asociados al CDP (puede venir vacía).
            var items = new List<CdpItem>();

            // "ItemsCDP" es un arreglo de líneas de detalle.
            if (expedicion.TryGetProperty("ItemsCDP", out JsonElement itemsElement) &&
                itemsElement.ValueKind == JsonValueKind.Array)
            {
                var indice = 0;

                // Cada elemento del arreglo se mapea a una fila hija.
                foreach (var item in itemsElement.EnumerateArray())
                {
                    indice++;
                    items.Add(new CdpItem
                    {
                        Oid = Guid.NewGuid().ToString("N"),
                        NrVersion = 1,
                        BnCreated = bnCreated,
                        FgEnabled = 1,
                        IdItemCdp = indice,
                        NnSolicitudCdp = codSolCdp,
                        CodPosicionGasto = GetString(item, "CodPosicionGasto"),
                        NmPosicionGasto = GetString(item, "NomPosicionGasto"),
                        CodFuenteFinan = GetString(item, "CodFuenteFinanciacion"),
                        NmFuenteFinan = GetString(item, "NomFuenteFinanciacion"),
                        CodRecurPptal = GetString(item, "CodRecursoPresupuestal"),
                        NmRecurPptal = GetString(item, "NomRecursoPresupuestal"),
                        CodSituacionFon = GetString(item, "CodSituacionFondos"),
                        NmSituacionFon = GetString(item, "NomSituacionFondos"),
                        CodDepAfecGasto = GetString(item, "CodDepAfectacionGasto"),
                        NmDepAfecGasto = GetString(item, "NomDepAfectacionGasto"),
                        VlItem = ParseMonedaSiif(GetString(item, "ValorItem")),
                        VlSaldoCopromet = ParseMonedaSiif(GetString(item, "SaldoComprometer")),
                        FechaCarga = ahora
                    });
                }
            }

            // Una transacción de aplicación (implementada en el repositorio) persiste cabecera + detalle.
            return await _cdpRepository.SaveCdpAsync(cabecera, items, cancellationToken);
        }

        /// <summary>Convierte NNSOLICITUDCDP decimal a cadena CodSolCDP sin notación científica.</summary>
        private static string FormatCodSolCdp(decimal nnSolicitudCdp)
        {
            if (nnSolicitudCdp == decimal.Truncate(nnSolicitudCdp))
                return ((long)nnSolicitudCdp).ToString(CultureInfo.InvariantCulture);

            return nnSolicitudCdp.ToString(CultureInfo.InvariantCulture);
        }

        private static string? GetString(JsonElement el, string name) =>
            el.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String
                ? p.GetString()
                : (p.ValueKind == JsonValueKind.Number ? p.GetRawText() : null);

        private static decimal ParseMonedaSiif(string? valorMoneda)
        {
            if (string.IsNullOrWhiteSpace(valorMoneda)) return 0m;
            string valorLimpio = valorMoneda.Replace(".", "").Replace(",", ".");
            if (decimal.TryParse(valorLimpio, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal res))
                return res;
            return 0m;
        }
    }
}
