namespace SSF.Interop.SIIFNacion.Application.DTOs.Common;

/// <summary>
/// Resumen de operaciones de persistencia en una ejecución (API o Worker).
/// </summary>
public sealed class PersistenciaOperacionDto
{
    public int RegistrosInsertados { get; set; }
    public int RegistrosDeshabilitados { get; set; }
    public int RegistrosEliminados { get; set; }
    public int RegistrosActualizados { get; set; }
    public int RegistrosOmitidos { get; set; }
    public DateTime? FechaActualiza { get; set; } = DateTime.Now;

    public static PersistenciaOperacionDto Vacio() => new();

    public void Sumar(PersistenciaOperacionDto otro)
    {
        RegistrosInsertados += otro.RegistrosInsertados;
        RegistrosDeshabilitados += otro.RegistrosDeshabilitados;
        RegistrosEliminados += otro.RegistrosEliminados;
        RegistrosActualizados += otro.RegistrosActualizados;
        RegistrosOmitidos += otro.RegistrosOmitidos;
    }
}
