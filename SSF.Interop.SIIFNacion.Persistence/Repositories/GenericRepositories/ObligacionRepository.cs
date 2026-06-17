using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SSF.Interop.SIIFNacion.Application.Contracts.Persistence;
using SSF.Interop.SIIFNacion.Domain.Siif;
using SSF.Interop.SIIFNacion.Persistence.DBContext;

namespace SSF.Interop.SIIFNacion.Persistence.Repositories.GenericRepositories
{
    public sealed class ObligacionRepository : IObligacionRepository
    {
        private readonly GestordocDbContext _context;

        public ObligacionRepository(GestordocDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlySet<string>> GetExistingBusinessKeysAsync(
            string codigoPci,
            IReadOnlyCollection<decimal?> codigosObligacion,
            IReadOnlyCollection<string?> numerosDocSoporte,
            CancellationToken cancellationToken)
        {
            // Page size máximo es 50; filtramos por CODIGOPCI + CODIGOOBLIGACIO (+ NMDOCSOPORTE si viene),
            // para reducir el volumen. El match exacto del "composite" se hace en memoria.
            var codigos = codigosObligacion
                .Where(x => x.HasValue)
                .Select(x => x!.Value)
                .Distinct()
                .ToList();

            var docs = numerosDocSoporte
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var q = _context.SiifObligaciones.AsNoTracking()
                .Where(x => x.CodigoPci == codigoPci);

            if (codigos.Count > 0)
                q = q.Where(x => x.CodigoObligacio.HasValue && codigos.Contains(x.CodigoObligacio.Value));

            if (docs.Count > 0)
                q = q.Where(x => x.NmDocSoporte != null && docs.Contains(x.NmDocSoporte));

            var existentes = await q
                .Select(x => new
                {
                    x.CodigoPci,
                    x.CodigoObligacio,
                    x.SolicitudCdp,
                    x.CodCdp,
                    x.CodigoCompromis,
                    x.CodCuentaXPagar,
                    x.NmDocSoporte
                })
                .ToListAsync(cancellationToken);

            return existentes
                .Select(x => BusinessKey(
                    x.CodigoPci,
                    x.CodigoObligacio,
                    x.SolicitudCdp,
                    x.CodCdp,
                    x.CodigoCompromis,
                    x.CodCuentaXPagar,
                    x.NmDocSoporte))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        public Task AddRangeAsync(IEnumerable<SiifObligacion> rows, CancellationToken cancellationToken) =>
            _context.SiifObligaciones.AddRangeAsync(rows, cancellationToken);

        public Task SaveChangesAsync(CancellationToken cancellationToken) =>
            _context.SaveChangesAsync(cancellationToken);

        internal static string BusinessKey(
            string? codigoPci,
            decimal? codigoObligacion,
            decimal? solicitudCdp,
            decimal? codCdp,
            decimal? codigoCompromiso,
            string? codCuentaXPagar,
            string? nmDocSoporte)
        {
            static string S(string? s) => string.IsNullOrWhiteSpace(s) ? "" : s.Trim();
            static string D(decimal? d) => d.HasValue ? d.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "";

            return string.Join("|",
                S(codigoPci),
                D(codigoObligacion),
                D(solicitudCdp),
                D(codCdp),
                D(codigoCompromiso),
                S(codCuentaXPagar),
                S(nmDocSoporte));
        }
    }
}

