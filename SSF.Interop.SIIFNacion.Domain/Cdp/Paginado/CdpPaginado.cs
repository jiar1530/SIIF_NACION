using System;

namespace SSF.Interop.SIIFNacion.Domain.Cdp
{
    public class CdpPaginado
    {
        public string Oid { get; set; } = null!;
        public decimal? NrVersion { get; set; }
        public decimal? BnCreated { get; set; }
        public decimal? FgEnabled { get; set; }
        public string? OidRevisionForm { get; set; }
        public decimal? FgSystem { get; set; }
        public decimal? BnUpdated { get; set; }
        public string? NmUserUpdate { get; set; }
        public string? CodPciConexion { get; set; }
        public string? DescPciConexion { get; set; }
        public string? DescripcionSubunidad { get; set; }
        public string? CodSubNidad { get; set; }
        public decimal? VlInicial { get; set; }
        public decimal? NnSolicitudCdp { get; set; }
        // numeric(28,0) — cambiado de string a decimal (eliminado HasConversion manual)
        public decimal? NnDocumento { get; set; }
        // datetime en BD 4.0
        public DateTime? DtRegistro { get; set; }
        // datetime en BD 4.0
        public DateTime? DtCreacion { get; set; }
        public string? TipoCdp { get; set; }
        public string? Estado { get; set; }
        public string? Objeto { get; set; }
        public string? CodDepAfectacio { get; set; }
        public string? DesDepAfectacio { get; set; }
        public string? CodPosGasto { get; set; }
        public string? DesPosGasto { get; set; }
        public string? CodFuente { get; set; }
        public string? DesFuente { get; set; }
        public string? CodRecurso { get; set; }
        public string? DesRecurso { get; set; }
        public string? CodigoSituacion { get; set; }
        public string? DesSituacion { get; set; }
        public decimal? VlOperaciones { get; set; }
        public decimal? VlActual { get; set; }
        public decimal? SaldoPorComp { get; set; }
        public decimal? VlBloqueado { get; set; }
        public string? ListaCompromiso { get; set; }
        public string? ListaObligacion { get; set; }
        public string? ListaReintegro { get; set; }
        public string? ListCuentasXpagar { get; set; }
        public string? ListaOrdenDePago { get; set; }
        public DateTime? FechaActualiza { get; set; }
    }
}
