using Microsoft.EntityFrameworkCore;
using SSF.Interop.SIIFNacion.Domain.Cdp;
using SSF.Interop.SIIFNacion.Persistence.DBContext;

public class CdpCompromisoRepository : ICdpCompromisoRepository
{
    private readonly CompromisoDynContext _context;

    public CdpCompromisoRepository(CompromisoDynContext context)
    {
        _context = context;
    }

    public async Task SaveAsync(DynTblCCompPtal comp, CancellationToken cancellationToken)
    {
        await _context.Compromisos.AddAsync(comp, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// BUG FIX: usa IdCompromiso (el código de SIIF) en lugar de ValorInicial.
    /// </summary>
    public async Task<bool> ExistsAsync(long idCompromiso, CancellationToken cancellationToken)
    {
        return await _context.Compromisos
            .AnyAsync(c => c.IdCompromiso == idCompromiso, cancellationToken);
    }

    public Task ResetIdentityIfEmpty()
    {
        // No hacer nada, las tablas no tienen columna IDENTITY, usan OID varchar(32)
        return Task.CompletedTask;
    }
}