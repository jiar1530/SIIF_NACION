using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using SSF.Interop.SIIFNacion.Application.Contracts.Persistence;
using SSF.Interop.SIIFNacion.Domain.Auditoria;

namespace SSF.Interop.SIIFNacion.Application.Common.Auditoria
{
    public sealed class DynEfwAuditoriaLogger : IAuditoriaLogger
    {
        private const int MaxPayloadChars = 200_000; // evita filas gigantes por respuestas masivas
        private const string AplicacionDefault = "SSF.Interop.SIIFNacion.API";

        private readonly IAuditoriaRepository _repository;

        public DynEfwAuditoriaLogger(IAuditoriaRepository repository)
        {
            _repository = repository;
        }

        public Task InfoAsync(
            string idTramite,
            string puntoDeControl,
            string mensaje,
            string? peticion,
            string? respuesta,
            string? tiempoRq,
            string? tiempoRs,
            string? estadoFinal,
            string? nmUserUpdate,
            CancellationToken cancellationToken) =>
            WriteAsync(
                nivel: SiifAuditoriaNivel.Info,
                idTramite,
                puntoDeControl,
                mensaje,
                peticion,
                respuesta,
                tiempoRq,
                tiempoRs,
                estadoFinal,
                nmUserUpdate,
                exception: null,
                cancellationToken);

        public Task WarnAsync(
            string idTramite,
            string puntoDeControl,
            string mensaje,
            string? peticion,
            string? respuesta,
            string? tiempoRq,
            string? tiempoRs,
            string? estadoFinal,
            string? nmUserUpdate,
            CancellationToken cancellationToken) =>
            WriteAsync(
                nivel: SiifAuditoriaNivel.Warn,
                idTramite,
                puntoDeControl,
                mensaje,
                peticion,
                respuesta,
                tiempoRq,
                tiempoRs,
                estadoFinal,
                nmUserUpdate,
                exception: null,
                cancellationToken);

        public Task ErrorAsync(
            string idTramite,
            string puntoDeControl,
            string mensaje,
            string? peticion,
            string? respuesta,
            string? tiempoRq,
            string? tiempoRs,
            string? estadoFinal,
            string? nmUserUpdate,
            Exception? exception,
            CancellationToken cancellationToken) =>
            WriteAsync(
                nivel: SiifAuditoriaNivel.Error,
                idTramite,
                puntoDeControl,
                mensaje,
                peticion,
                respuesta,
                tiempoRq,
                tiempoRs,
                estadoFinal,
                nmUserUpdate,
                exception,
                cancellationToken);

        private Task WriteAsync(
            string nivel,
            string idTramite,
            string puntoDeControl,
            string mensaje,
            string? peticion,
            string? respuesta,
            string? tiempoRq,
            string? tiempoRs,
            string? estadoFinal,
            string? nmUserUpdate,
            Exception? exception,
            CancellationToken cancellationToken)
        {
            if (nivel == "ERROR" || exception != null)
            {
                Console.WriteLine($"\n[AUDIT ERROR] {puntoDeControl}: {mensaje}\nEXCEPTION: {exception?.ToString()}\n");
            }
            return Task.CompletedTask;
        }
    }
}

