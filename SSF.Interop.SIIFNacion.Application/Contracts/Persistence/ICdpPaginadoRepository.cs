using SSF.Interop.SIIFNacion.Domain.Cdp;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public interface ICdpPaginadoRepository
{
    // Guardar un solo registro
    Task SaveAsync(CdpPaginado cdp, CancellationToken cancellationToken);

    // Guardar varios registros en un solo llamado
    Task<int> SaveRangeAsync(IEnumerable<CdpPaginado> cdps, CancellationToken cancellationToken);

    // Verificar si ya existe un registro
    Task<bool> ExistsAsync(string codigoPci, int numeroSolicitud, CancellationToken cancellationToken);

    Task DisableByAnioVigenciaAsync(string anioVigencia, CancellationToken cancellationToken);

    /// <summary>Elimina físicamente todos los registros de DYNTBLCDPPAGINADO para el año de vigencia indicado. Se usa antes de repoblar.</summary>
    Task<int> DeleteByAnioVigenciaAsync(string anioVigencia, CancellationToken cancellationToken);

    /// <summary>
    /// Emite en streaming los <c>NNSOLICITUDCDP</c> distintos con <c>FGENABLED = 1</c> desde <c>DYNTBLCDPPAGINADO</c>.
    /// Usado por <c>ConsultarCdpQueryHandler</c> para invocar SIIF sin cargar miles de filas en memoria.
    /// </summary>
    /// <param name="codPciConexion">Si se indica, filtra por <c>CODPCICONEXION</c> (equivalente a <c>IdentificacionPCI</c> del request).</param>
    /// <param name="cancellationToken">Cancelación cooperativa entre valores emitidos.</param>
    IAsyncEnumerable<decimal> EnumerateDistinctNnSolicitudCdpActivosAsync(
        string? codPciConexion,
        CancellationToken cancellationToken);
}
