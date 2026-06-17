using SSF.Interop.SIIFNacion.Application.Common.Auditoria;
using SSF.Interop.SIIFNacion.Application.DTOs.Common;

namespace SSF.Interop.SIIFNacion.Worker;

/// <summary>
/// Registra en DYNEFWAUDITORIA los contadores de persistencia devueltos por los handlers.
/// </summary>
internal static class WorkerPersistenciaAuditoria
{
    public static async Task RegistrarAsync(
        IAuditoriaLogger audit,
        string idTramite,
        string? usuario,
        PersistenciaOperacionDto persistencia,
        CancellationToken cancellationToken,
        PersistenciaOperacionDto? persistenciaListaPaginada = null,
        PersistenciaOperacionDto? persistenciaDetalleRp = null)
    {
        if (persistenciaListaPaginada is not null)
        {
            await audit.InfoAsync(
                idTramite,
                SiifPuntoDeControl.InsercionBd,
                FormatearMensaje("Persistencia fase lista paginada (DYNTBLCOMPROMPAGIN)", persistenciaListaPaginada),
                null,
                null,
                null,
                null,
                null,
                usuario,
                cancellationToken);
        }

        if (persistenciaDetalleRp is not null)
        {
            await audit.InfoAsync(
                idTramite,
                SiifPuntoDeControl.InsercionBd,
                FormatearMensaje("Persistencia fase detalle RP (DYNTBLCCOMPPTAL)", persistenciaDetalleRp),
                null,
                null,
                null,
                null,
                null,
                usuario,
                cancellationToken);
        }

        var punto = persistencia.RegistrosDeshabilitados > 0
            ? SiifPuntoDeControl.ActualizacionBd
            : SiifPuntoDeControl.InsercionBd;

        await audit.InfoAsync(
            idTramite,
            punto,
            FormatearMensaje("Resumen persistencia worker", persistencia),
            null,
            null,
            null,
            null,
            null,
            usuario,
            cancellationToken);
    }

    private static string FormatearMensaje(string titulo, PersistenciaOperacionDto p) =>
        $"{titulo}. insertados={p.RegistrosInsertados}, actualizados={p.RegistrosActualizados}, " +
        $"deshabilitados={p.RegistrosDeshabilitados}, eliminados={p.RegistrosEliminados}, omitidos={p.RegistrosOmitidos}";
}
