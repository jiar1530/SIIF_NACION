namespace SSF.Interop.SIIFNacion.Domain.Cdp
{
    /// <summary>
    /// Entidad que mapea la tabla GESTORDOC.dbo.DYNTBLCOMPROMPAGIN.
    /// Almacena cada ítem de la lista paginada de compromisos RP devuelta por SIIF
    /// (servicio ConsultaListaCompromisospaginado / WSREPG039C_001).
    /// PK: OID varchar(32) — mismo patrón Gestordoc.
    /// Campos eliminados definitivamente por no existir en la BD de producción:
    ///   OidRevisionForm, FgSystem, BnUpdated, IdCompromiso, IdPci, CodCompromiso,
    ///   VigenciaCod, VigenciaNm, CodDependencia, Fuente, Situacion, Recursos,
    ///   VlActual, TipoIdentificac, NnIdentificacio, CuentasPagar, Observaciones, AnioVigencia.
    /// </summary>
    public class DynTblCompromPagin
    {
        // ── Control Gestordoc ────────────────────────────────────────────────────
        public string Oid { get; set; } = default!;
        public decimal NrVersion { get; set; } = 1;
        // numeric(28,12) — cambiado de long a decimal
        public decimal BnCreated { get; set; }
        public decimal FgEnabled { get; set; } = 1;
        public string? NmUserUpdate { get; set; }

        // ── Descripción PCI ───────────────────────────────────────────────────────
        public string? DescripcionPci { get; set; }

        // ── Fechas — datetime en BD 4.0 ───────────────────
        public DateTime? FechaRegistro { get; set; }
        public DateTime? FechaCreacion { get; set; }

        // ── Estado ───────────────────────────────────────────────────────────────
        public string? Estado { get; set; }

        // ── Clasificación presupuestal ───────────────────────────────────────────
        public string? DescripcionDep { get; set; }
        public string? CodPGasto { get; set; }
        public string? DesPGasto { get; set; }
        public string? CodFuente { get; set; }
        public string? CodSituacion { get; set; }
        public string? CodRecurso { get; set; }

        // ── Valores monetarios ───────────────────────────────────────────────────
        public decimal? VlInicial { get; set; }
        public decimal? VlOperaciones { get; set; }
        /// <summary>VLACTUALDEDUCCIONES — nuevo campo en BD numeric(28,12)</summary>
        public decimal? VlActualDeducciones { get; set; }
        /// <summary>vlactualposicion — nuevo campo en BD numeric(28,12)</summary>
        public decimal? VlActualPosicion { get; set; }
        public decimal? SaldoUtilizar { get; set; }

        // ── Tercero / beneficiario ────────────────────────────────────────────────
        public string? NmRazonSocial { get; set; }

        // ── Pago ─────────────────────────────────────────────────────────────────
        public string? MedioPago { get; set; }
        public string? TipoCuenta { get; set; }
        public string? NnCuenta { get; set; }
        public string? EstadoCuenta { get; set; }
        public string? NitEntFinan { get; set; }
        public string? DesEntFinan { get; set; }

        // ── Referencias cruzadas ─────────────────────────────────────────────────
        public decimal? CodCdp { get; set; }
        public string? Obligaciones { get; set; }
        public string? OrdenesPago { get; set; }
        public string? Reintegros { get; set; }

        // ── Documento soporte ─────────────────────────────────────────────────────
        // datetime en BD 4.0
        public DateTime? FechaDocSoporte { get; set; }
        public string? TipoDocSoporte { get; set; }
        public string? NumeroDocSoporte { get; set; }

        // ── Control de carga — datetime en BD 4.0 ─────────
        public DateTime? FechaCarga { get; set; }
        public DateTime? FechaActualiza { get; set; }
    }
}