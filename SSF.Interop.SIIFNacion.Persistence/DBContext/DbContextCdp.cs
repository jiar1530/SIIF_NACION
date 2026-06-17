using Microsoft.EntityFrameworkCore;
using SSF.Interop.SIIFNacion.Domain.Cdp;

namespace SSF.Interop.SIIFNacion.Persistence.DBContext
{
    public class DbContextCdp : DbContext
    {
        public DbContextCdp(DbContextOptions<DbContextCdp> options) : base(options) { }

        public DbSet<CdpPaginado> Cdps { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<CdpPaginado>(entity =>
            {
                entity.ToTable("DYNTBLCDPPAGINADO", "dbo");

                entity.HasKey(e => e.Oid);

                // Columnas principales
                entity.Property(e => e.Oid).HasColumnName("OID").HasMaxLength(36);
                entity.Property(e => e.NrVersion).HasColumnName("NRVERSION").HasColumnType("numeric(10,0)");
                entity.Property(e => e.BnCreated).HasColumnName("BNCREATED").HasColumnType("numeric(28,12)");
                entity.Property(e => e.FgEnabled).HasColumnName("FGENABLED").HasColumnType("numeric(2,0)");
                entity.Property(e => e.OidRevisionForm).HasColumnName("OIDREVISIONFORM").HasMaxLength(32);
                entity.Property(e => e.FgSystem).HasColumnName("FGSYSTEM").HasColumnType("numeric(2,0)");
                entity.Property(e => e.BnUpdated).HasColumnName("BNUPDATED").HasColumnType("numeric(28,12)");
                entity.Property(e => e.NmUserUpdate).HasColumnName("NMUSERUPDATE").HasMaxLength(255);

                // Datos de CDP
                entity.Property(e => e.CodPciConexion).HasColumnName("CODPCICONEXION").HasMaxLength(400);
                entity.Property(e => e.DescPciConexion).HasColumnName("DESCPCICONEXION").HasMaxLength(2040);
                entity.Property(e => e.CodSubNidad).HasColumnName("CODSUBNIDAD").HasMaxLength(400);
                entity.Property(e => e.DescripcionSubunidad).HasColumnName("DESCSUBUNIDAD").HasMaxLength(2040);
                entity.Property(e => e.VlInicial).HasColumnName("VLINICIAL").HasColumnType("decimal(20,8)");
                entity.Property(e => e.NnSolicitudCdp).HasColumnName("NNSOLICITUDCDP").HasColumnType("numeric(28,0)");

                // numeric(28,0) — antes string con HasConversion; ahora decimal directo
                entity.Property(e => e.NnDocumento)
                    .HasColumnName("NNDOCUMENTO")
                    .HasColumnType("numeric(28,0)");

                // datetime en BD 4.0
                entity.Property(e => e.DtRegistro)
                    .HasColumnName("FECHAREGISTRO")
                    .HasColumnType("datetime");

                // datetime en BD 4.0
                entity.Property(e => e.DtCreacion)
                    .HasColumnName("FECHACREACION")
                    .HasColumnType("datetime");

                entity.Property(e => e.TipoCdp).HasColumnName("TIPOCDP").HasMaxLength(400);
                entity.Property(e => e.Estado).HasColumnName("ESTADO").HasMaxLength(400);
                entity.Property(e => e.Objeto).HasColumnName("OBJETO").HasColumnType("varchar(max)");
                entity.Property(e => e.CodDepAfectacio).HasColumnName("CODDEPAFECTACIO").HasMaxLength(400);
                entity.Property(e => e.DesDepAfectacio).HasColumnName("DESDEPAFECTACIO").HasMaxLength(2040);
                entity.Property(e => e.CodPosGasto).HasColumnName("CODPOSGASTO").HasMaxLength(400);
                entity.Property(e => e.DesPosGasto).HasColumnName("DESPOSGASTO").HasColumnType("varchar(max)");
                entity.Property(e => e.CodFuente).HasColumnName("CODFUENTE").HasMaxLength(400);
                entity.Property(e => e.DesFuente).HasColumnName("DESFUENTE").HasMaxLength(2040);
                entity.Property(e => e.CodRecurso).HasColumnName("CODRECURSO").HasMaxLength(400);
                entity.Property(e => e.DesRecurso).HasColumnName("DESRECURSO").HasMaxLength(2040);
                entity.Property(e => e.CodigoSituacion).HasColumnName("CODIGOSITUACION").HasMaxLength(400);
                entity.Property(e => e.DesSituacion).HasColumnName("DESSITUACION").HasMaxLength(400);
                entity.Property(e => e.VlOperaciones).HasColumnName("VLOPERACIONES").HasColumnType("decimal(20,8)");
                entity.Property(e => e.VlActual).HasColumnName("VLACTUAL").HasColumnType("decimal(20,8)");
                entity.Property(e => e.SaldoPorComp).HasColumnName("SALDOPORCOMP").HasColumnType("decimal(20,8)");
                entity.Property(e => e.VlBloqueado).HasColumnName("VLBLOQUEADO").HasColumnType("decimal(20,8)");

                // Listas
                entity.Property(e => e.ListaCompromiso).HasColumnName("LISTACOMPROMISO").HasColumnType("varchar(max)");
                entity.Property(e => e.ListCuentasXpagar).HasColumnName("LISTCUENTASXPAG").HasColumnType("varchar(max)");
                entity.Property(e => e.ListaObligacion).HasColumnName("LISTAOBLIGACION").HasColumnType("varchar(max)");
                entity.Property(e => e.ListaOrdenDePago).HasColumnName("LISTORDENDEPAGA").HasColumnType("varchar(max)");
                entity.Property(e => e.ListaReintegro).HasColumnName("LISTAREINTEGRO").HasColumnType("varchar(max)");
                entity.Property(e => e.FechaActualiza).HasColumnName("FECHAACTUALIZA").HasColumnType("datetime");
            });
        }
    }
}