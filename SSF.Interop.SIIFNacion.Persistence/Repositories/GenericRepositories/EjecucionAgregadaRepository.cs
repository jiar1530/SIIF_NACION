using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using SSF.Interop.SIIFNacion.Application.Contracts.Persistence;
using SSF.Interop.SIIFNacion.Domain.Siif;
using SSF.Interop.SIIFNacion.Persistence.DBContext;

namespace SSF.Interop.SIIFNacion.Persistence.Repositories.GenericRepositories
{
    /// <summary>
    /// Repositorio concreto para DYNTBLEJECUCIONAGR.
    /// Reutiliza GestordocDbContext igual que ObligacionApoRepository.
    /// </summary>
    public class EjecucionAgregadaRepository : IEjecucionAgregadaRepository
    {
        private readonly GestordocDbContext _context;

        public EjecucionAgregadaRepository(GestordocDbContext context)
        {
            _context = context;
        }

        /// <inheritdoc/>
        public async Task<int> SaveRangeAsync(IEnumerable<SiifEjecucionAgregada> registros, CancellationToken cancellationToken)
        {
            var lista = registros as IList<SiifEjecucionAgregada> ?? registros.ToList();
            if (lista.Count == 0) return 0;

            await _context.EjecucionesAgregadas.AddRangeAsync(lista, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return lista.Count;
        }

        /// <inheritdoc/>
        public async Task<bool> ExistsAsync(decimal anioFiscal, string posicionGasto, CancellationToken cancellationToken)
        {
            return await _context.EjecucionesAgregadas
                .AnyAsync(e => e.AnioFiscal == anioFiscal && e.PosicionGasto == posicionGasto, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<int> DeleteByAnioFiscalAsync(int anioFiscal, CancellationToken cancellationToken)
        {
            var registros = await _context.EjecucionesAgregadas
                .Where(e => e.AnioFiscal == anioFiscal)
                .ToListAsync(cancellationToken);

            if (registros.Count == 0) return 0;

            _context.EjecucionesAgregadas.RemoveRange(registros);
            await _context.SaveChangesAsync(cancellationToken);
            return registros.Count;
        }
    }
}
