namespace SSF.Interop.SIIFNacion.Domain.Siif
{
    /// <summary>
    /// Entidad de dominio para la tabla DYNTBLEJECUCIONAGR.
    /// Convención de nombres: PascalCase en C#, columna en MAYÚSCULAS (mapeada en el DBContext).
    /// </summary>
    public class SiifEjecucionAgregada
    {
        // 🔑 Clave primaria varchar(32) — se genera como Guid.N antes del insert
        public string Oid { get; set; } = default!;

        // Campos de control de versión/sistema (patrón Gestordoc)
        public decimal NrVersion { get; set; } = 1;
        // numeric(28,12) — cambiado de long a decimal
        public decimal BnCreated { get; set; }
        public decimal FgEnabled { get; set; } = 1;
        public string? OidRevisionForm { get; set; }
        public decimal FgSystem { get; set; } = 0;
        // numeric(28,12) — cambiado de long a decimal
        public decimal BnUpdated { get; set; } = 0;

        // Campos faltantes añadidos según BD
        public string? NmUserUpdate { get; set; }
        public string? IdejeAgrega { get; set; }

        // 📅 Año fiscal — numeric(4,0), cambiado de decimal a int
        public int? AnioFiscal { get; set; }

        // Campos PCI faltantes añadidos según BD
        public string? CodPci { get; set; }
        public string? NomPci { get; set; }
        public string? Periodo { get; set; }
        public string? DesPci { get; set; }
        public string? SituacionFondos { get; set; }
        public string? FuenteFinancia { get; set; }
        public string? RecursoPptal { get; set; }

        // 📝 Posición de gasto — varchar(2040)
        public string? PosicionGasto { get; set; }
        public string? DesPosGasto { get; set; }

        // 💰 Valores de apropiación — numeric(28,12)
        public decimal? ApropiacionInicial { get; set; }
        public decimal? ApropiacionAdicionada { get; set; }
        public decimal? ApropiacionReducida { get; set; }
        public decimal? ApropiacionVigente { get; set; }
        public decimal? ApropiacionBloqueada { get; set; }
        public decimal? ApropiacionDisponible { get; set; }

        // 📊 Valores de ejecución — numeric(28,12)
        public decimal? VlCdp { get; set; }
        public decimal? VlCompromiso { get; set; }
        public decimal? VlObligacion { get; set; }
        public decimal? VlOrdenPago { get; set; }
        public decimal? VlPago { get; set; }

        // ⏱️ Fecha de carga — datetime en BD 4.0
        public DateTime? FechaCarga { get; set; }
        public DateTime? FechaActualiza { get; set; }
    }
}
