using System;
using System.Collections.Generic;

namespace Fin.Build
{
    public static class FormMapper
    {
        private static readonly Dictionary<string, string> Map =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "BS|Assets|Amount", "fin:Assets" },
                { "BS|Liabilities|Amount", "fin:Liabilities" },
                { "BS|Equity|Amount", "fin:Equity" },
                { "BS|R010|C1", "fin:Assets" },
                { "BS|R020|C1", "fin:Liabilities" },
                { "BS|R030|C1", "fin:Equity" },
                { "PL|Revenue|Amount", "fin:Revenue" },
                { "PL|NetIncome|Amount", "fin:NetIncome" },
                { "PL|R010|C1", "fin:Revenue" },
                { "PL|R020|C1", "fin:NetIncome" }
            };

        public static string ResolveConceptQName(string formCode, string rowCode, string columnCode)
        {
            if (string.IsNullOrWhiteSpace(formCode) || string.IsNullOrWhiteSpace(rowCode))
            {
                return null;
            }

            var col = string.IsNullOrWhiteSpace(columnCode) ? "Amount" : columnCode;
            var key = formCode.Trim() + "|" + rowCode.Trim() + "|" + col.Trim();
            string qname;
            if (Map.TryGetValue(key, out qname))
            {
                return qname;
            }

            return "fin:" + formCode.Trim() + "_" + rowCode.Trim();
        }

        public static IReadOnlyDictionary<string, string> DefaultMap => Map;
    }
}
