using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SSF.Interop.SIIFNacion.Domain.Siif;

namespace SSF.Interop.SIIFNacion.Application.Contracts.Persistence
{
    /// <summary>Persistencia de obligaciones homologadas (tabla <c>DYNTBLOBLIGACION</c>).</summary>
    public interface IObligacionRepository
    {
        /// <summary>
        /// Devuelve las llaves de negocio existentes, para evitar duplicados.
        /// La búsqueda se ejecuta con filtros "amplios" en SQL y el match final se completa en memoria por página.
        /// </summary>
        Task<IReadOnlySet<string>> GetExistingBusinessKeysAsync(
            string codigoPci,
            IReadOnlyCollection<decimal?> codigosObligacion,
            IReadOnlyCollection<string?> numerosDocSoporte,
            CancellationToken cancellationToken);

        Task AddRangeAsync(IEnumerable<SiifObligacion> rows, CancellationToken cancellationToken);
        Task SaveChangesAsync(CancellationToken cancellationToken);
    }
}

