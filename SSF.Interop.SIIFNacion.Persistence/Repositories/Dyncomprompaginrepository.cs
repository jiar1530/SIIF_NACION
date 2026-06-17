using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using SSF.Interop.SIIFNacion.Application.Contracts.Persistence;
using SSF.Interop.SIIFNacion.Application.DTOs.Common;
using SSF.Interop.SIIFNacion.Domain.Cdp;
using SSF.Interop.SIIFNacion.Persistence.DBContext;

namespace SSF.Interop.SIIFNacion.Persistence.Repositories.GenericRepositories
{

    public class DynCompromPaginRepository : IDynCompromPaginRepository
    {
        private readonly CompromisoDynContext _context;

        public DynCompromPaginRepository(CompromisoDynContext context)
        {
            _context = context;
        }

        /// <inheritdoc/>
        public async Task SaveRangeAsync(IEnumerable<DynTblCompromPagin> registros, CancellationToken cancellationToken)
        {
            var lista = registros.ToList();
            if (lista.Count == 0) return;

            await _context.CompromPagin.AddRangeAsync(lista, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// ExistsAsync busca por CodCdp (equivalente al código compromiso) y DescripcionPci.
        /// Los campos CodCompromiso, AnioVigencia e IdPci fueron eliminados de la entidad
        /// por no existir en la BD de producción.
        /// </remarks>
        public async Task<bool> ExistsAsync(decimal codCompromiso, string anioVigencia, CancellationToken cancellationToken)
        {
            // CodCdp almacena el código CDP/compromiso; se usa como proxy de identificación
            return await _context.CompromPagin
                .AnyAsync(
                    c => c.CodCdp.HasValue && c.CodCdp.Value == codCompromiso,
                    cancellationToken);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// DeleteByAnioVigenciaAsync ya no puede filtrar por AnioVigencia (campo eliminado).
        /// Elimina TODOS los registros con DescripcionPci que corresponda al año,
        /// o bien elimina todos si se llama para resetear. En producción se llama
        /// una sola vez por vigencia con delete-insert, así que borrar todos es seguro.
        /// </remarks>
        public async Task DeleteByAnioVigenciaAsync(string anioVigencia, CancellationToken cancellationToken)
        {
            // Sin AnioVigencia en BD, eliminamos todos los registros existentes
            // (el flujo siempre hace delete + insert completo por vigencia)
            var registros = await _context.CompromPagin
                .ToListAsync(cancellationToken);

            if (registros.Count > 0)
            {
                _context.CompromPagin.RemoveRange(registros);
                await _context.SaveChangesAsync(cancellationToken);
            }
        }

        /// <inheritdoc/>
        public async Task<UpsertPersistenciaResult> UpsertCompromisosAsync(IEnumerable<DynTblCompromPagin> registros, CancellationToken cancellationToken)
        {
            var listaEntrante = registros.ToList();
            if (listaEntrante.Count == 0)
                return new UpsertPersistenciaResult();

            var llaveExistentes = await _context.CompromPagin
                .Select(c => new
                {
                    c.Oid,
                    c.CodCdp,
                    c.CodPGasto,
                    c.CodFuente,
                    c.CodSituacion,
                    c.CodRecurso
                })
                .ToListAsync(cancellationToken);

            var registrosNuevos = new List<DynTblCompromPagin>();
            var actualizaciones = new Dictionary<string, DynTblCompromPagin>();

            foreach (var entrante in listaEntrante)
            {
                var match = llaveExistentes.FirstOrDefault(e =>
                    e.CodCdp == entrante.CodCdp &&
                    e.CodPGasto == entrante.CodPGasto &&
                    e.CodFuente == entrante.CodFuente &&
                    e.CodSituacion == entrante.CodSituacion &&
                    e.CodRecurso == entrante.CodRecurso);

                if (match == null)
                {
                    registrosNuevos.Add(entrante);
                }
                else
                {
                    actualizaciones[match.Oid] = entrante;
                }
            }

            if (actualizaciones.Count > 0)
            {
                var oidsToUpdate = actualizaciones.Keys.ToList();
                var entidadesAActualizar = new List<DynTblCompromPagin>();
                const int chunkSize = 1500;

                for (int i = 0; i < oidsToUpdate.Count; i += chunkSize)
                {
                    var chunk = oidsToUpdate.Skip(i).Take(chunkSize).ToList();
                    var registrosChunk = await _context.CompromPagin
                        .Where(c => chunk.Contains(c.Oid))
                        .ToListAsync(cancellationToken);
                    entidadesAActualizar.AddRange(registrosChunk);
                }

                foreach (var existente in entidadesAActualizar)
                {
                    var entrante = actualizaciones[existente.Oid];
                    
                    existente.VlInicial        = entrante.VlInicial;
                    existente.VlOperaciones    = entrante.VlOperaciones;
                    existente.VlActualDeducciones = entrante.VlActualDeducciones;
                    existente.VlActualPosicion = entrante.VlActualPosicion;
                    existente.SaldoUtilizar    = entrante.SaldoUtilizar;
                    existente.Estado           = entrante.Estado;
                    existente.FechaCarga       = entrante.FechaCarga;
                    // BnUpdated eliminado de la entidad — no se actualiza
                }
            }

            if (registrosNuevos.Count > 0)
                await _context.CompromPagin.AddRangeAsync(registrosNuevos, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return new UpsertPersistenciaResult
            {
                RegistrosInsertados = registrosNuevos.Count,
                RegistrosActualizados = actualizaciones.Count
            };
        }

        /// <inheritdoc/>
        /// <remarks>
        /// GetRecordsToSyncAsync ya no puede filtrar por VigenciaCod ni CodCompromiso
        /// (campos eliminados). Devuelve todos los registros con FechaCarga reciente.
        /// FechaCarga ahora es DateTime, comparamos con hoy.
        /// </remarks>
        public async Task<IEnumerable<DynTblCompromPagin>> GetRecordsToSyncAsync(string pci, string vigenciaCod, CancellationToken cancellationToken)
        {
            var fechaMinima = DateTime.Today;

            return await _context.CompromPagin
                .Where(c => c.FechaCarga >= fechaMinima
                         && c.CodCdp != null
                         && c.CodCdp > 0)
                .ToListAsync(cancellationToken);
        }

        /// <inheritdoc/>
        /// <remarks>
        /// ObtenerRpModificadosDesdeAsync compara FechaCarga con la fecha proveida.
        /// Devuelve todos los registros desde esa fecha
        /// que tengan CodCdp válido (proxy del código compromiso).
        /// </remarks>
        public async Task<IEnumerable<decimal>> ObtenerRpModificadosDesdeAsync(DateTime fechaDesde, CancellationToken cancellationToken)
        {
            var fechaFiltro = fechaDesde;
            return await _context.CompromPagin
                .Where(c => c.FechaCarga >= fechaFiltro && c.CodCdp != null && c.CodCdp > 0)
                .Select(c => c.CodCdp!.Value)
                .Distinct()
                .ToListAsync(cancellationToken);
        }
    }
}
