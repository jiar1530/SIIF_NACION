namespace SSF.Interop.SIIFNacion.Application.DTOs.Common;

public sealed class WipePersistenciaResult
{
    public int CompromisosEliminados { get; init; }
    public int ItemsEliminados { get; init; }

    public int TotalEliminados => CompromisosEliminados + ItemsEliminados;
}
