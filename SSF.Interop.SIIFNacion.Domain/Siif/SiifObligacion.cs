using System;

namespace SSF.Interop.SIIFNacion.Domain.Siif
{
    /// <summary>
    /// Obligación homologada persistida en la tabla <c>DYNTBLOBLIGACION</c> (esquema Gestordoc).
    /// </summary>
    public sealed class SiifObligacion
    {
        public string Oid { get; set; } = default!;

        public decimal? NrVersion { get; set; }
        public long? BnCreated { get; set; }
        public decimal? FgEnabled { get; set; }
        public string? OidRevisionForm { get; set; }
        public decimal? FgSystem { get; set; }
        public long? BnUpdated { get; set; }
        public string? NmUserUpdate { get; set; }

        public string? Estado { get; set; }
        public string? Estado1 { get; set; }
        public decimal? IdObligacion { get; set; }

        public string? CodigoPci { get; set; }
        public string? DescripcionPci { get; set; }
        public decimal? CodigoObligacio { get; set; }
        public string? VigenciaCodigo { get; set; }
        public string? VigenciaNom { get; set; }
        public DateTime? FechaRegistro { get; set; }
        public DateTime? FechaCreacion { get; set; }

        public decimal? ValorActual { get; set; }
        public decimal? VlDeducciones { get; set; }
        public decimal? VlObliNoOrdenTipo { get; set; }

        public string? NmDocIndentifi { get; set; }
        public string? NmRazonSocial { get; set; }
        public string? MedioPago { get; set; }
        public string? TipoCuenta { get; set; }
        public string? NumeroCuenta { get; set; }
        public string? EstadoCuenta { get; set; }
        public string? NitEntidadFinan { get; set; }
        public string? DesEntidadFinan { get; set; }

        public decimal? SolicitudCdp { get; set; }
        public decimal? CodCdp { get; set; }
        public decimal? CodigoCompromis { get; set; }
        public string? CodCuentaXPagar { get; set; }
        public string? Obligaciones { get; set; }
        public string? Reintegros { get; set; }
        public string? OrdenesPago { get; set; }

        public DateTime? FechaDocSoporte { get; set; }
        public string? TipoDocSoporte { get; set; }
        public string? NmDocSoporte { get; set; }
        public string? ObjetoCompromis { get; set; }

        public DateTime? FechaCarga { get; set; }
    }
}

