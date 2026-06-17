using System;
using System.Globalization;
using System.Text.Json;

namespace SSF.Interop.SIIFNacion.Application.Common.Utils
{
    public static class SiifDecimalNormalizer
    {
        /// <summary>
        /// 💱 Parsea strings con separadores de miles colombianos.
        /// Ejemplos: "1.234.567,89" → 1234567.89 | "500.000" → 500000 | null → null
        /// </summary>
        public static decimal? ParseDecimalNormalization(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return null;

            // 🔄 Quitar puntos de miles y reemplazar coma decimal por punto (formato colombiano → invariant)
            var limpio = valor.Trim()
                              .Replace(".", "")
                              .Replace(",", ".");

            return decimal.TryParse(limpio, NumberStyles.Any,
                                    CultureInfo.InvariantCulture, out var resultado)
                ? resultado
                : null;
        }

        /// <summary>
        /// 🛡️ Extrae de forma segura un valor decimal de un JsonElement buscando una propiedad.
        /// Retorna el valor redondeado a 2 decimales, o 0 si no existe o falla el parseo.
        /// Soporta tanto valores numéricos crudos como strings mal formados desde el SIIF.
        /// </summary>
        public static decimal SafeExtractDecimal(JsonElement el, string propName)
        {
            if (el.TryGetProperty(propName, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number)
                    return Math.Round(prop.GetDecimal(), 2, MidpointRounding.AwayFromZero);
                
                if (prop.ValueKind == JsonValueKind.String)
                {
                    var val = ParseDecimalNormalization(prop.GetString());
                    if (val.HasValue)
                        return Math.Round(val.Value, 2, MidpointRounding.AwayFromZero);
                }
            }
            return 0;
        }
    }
}
