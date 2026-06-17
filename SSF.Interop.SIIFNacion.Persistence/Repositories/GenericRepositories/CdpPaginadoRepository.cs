using Microsoft.EntityFrameworkCore;
using SSF.Interop.SIIFNacion.Domain.Cdp;
using SSF.Interop.SIIFNacion.Persistence.DBContext;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace SSF.Interop.SIIFNacion.Persistence.Repositories.GenericRepositories
{
    public class CdpPaginadoRepository : ICdpPaginadoRepository
    {
        // DbContext dedicado a DYNTBLCDPPAGINADO (registrado en PersistenceServicesRegistration).
        private readonly DbContextCdp _context;

        public CdpPaginadoRepository(DbContextCdp context)
        {
            _context = context;
        }

        public async Task SaveAsync(CdpPaginado cdp, CancellationToken cancellationToken)
        {
            await _context.Cdps.AddAsync(cdp, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<int> SaveRangeAsync(IEnumerable<CdpPaginado> cdps, CancellationToken cancellationToken)
        {
            var lista = cdps?.ToList() ?? new List<CdpPaginado>();
            if (lista.Count == 0) return 0;

            await _context.Cdps.AddRangeAsync(lista, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return lista.Count;
        }

        public async Task<bool> ExistsAsync(string codigoPci, int numeroSolicitud, CancellationToken cancellationToken)
        {
            return await _context.Cdps
                .AnyAsync(c => c.CodPciConexion == codigoPci
                            && c.NnSolicitudCdp == (decimal?)numeroSolicitud, cancellationToken);
        }

        public async Task DisableByAnioVigenciaAsync(string anioVigencia, CancellationToken cancellationToken)
        {
            var registrosActivos = await _context.Cdps
                .Where(x => x.FgEnabled == 1)
                .ToListAsync(cancellationToken);

            if (registrosActivos.Any())
            {
                foreach (var r in registrosActivos)
                {
                    r.FgEnabled = 0;
                }
                await _context.SaveChangesAsync(cancellationToken);
            }
        }

        public async Task<int> DeleteByAnioVigenciaAsync(string anioVigencia, CancellationToken cancellationToken)
        {
            // Se eliminó AnioVigencia de la entidad, se eliminan todos
            var registros = await _context.Cdps.ToListAsync(cancellationToken);

            if (registros.Count == 0) return 0;

            _context.Cdps.RemoveRange(registros);
            await _context.SaveChangesAsync(cancellationToken);
            return registros.Count;
        }

        /// <inheritdoc />
        public async IAsyncEnumerable<decimal> EnumerateDistinctNnSolicitudCdpActivosAsync(
            string? codPciConexion,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var query = _context.Cdps
                .AsNoTracking()
                .Where(c => c.FgEnabled == 1m && c.NnSolicitudCdp != null)
                .Select(c => c.NnSolicitudCdp!.Value)
                .Distinct();

            var list = await query.ToListAsync(cancellationToken);

            foreach (var nn in list)
            {
                yield return nn;
            }
        }
    }
}
