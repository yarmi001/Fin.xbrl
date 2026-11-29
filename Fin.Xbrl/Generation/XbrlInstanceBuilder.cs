using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using Fin.Core.Common;
using Fin.Core.Models;
using Fin.Xbrl.Taxonomy;

namespace Fin.Xbrl.Generation
{
    public sealed class XbrlInstanceBuilder
    {
        public XDocument Build(Report report, TaxonomyModel taxonomy)
        {
            if (report == null)
                throw new ArgumentNullException(nameof(report));
            if (taxonomy == null)
                throw new ArgumentNullException(nameof(taxonomy));
            if (report.Entity == null)
                throw new XbrlException("Report entity is required for XBRL generation.");
            if (report.Period == null)
                throw new XbrlException("Report period is required for XBRL generation.");

            XNamespace xbrli = AppConstants.XbrlNamespace;
            XNamespace link = AppConstants.XbrlLinkNamespace;
            XNamespace xlink = "http://www.w3.org/1999/xlink";
            XNamespace xsi = "http://www.w3.org/2001/XMLSchema-instance";
            XNamespace taxNs = taxonomy.TargetNamespace ?? "http://fin.xbrl.local/taxonomy/2024";
            var prefix = string.IsNullOrWhiteSpace(taxonomy.Prefix) ? "fin" : taxonomy.Prefix;

            var contextFactory = new XbrlContextFactory();
            var unitFactory = new XbrlUnitFactory();
            var facts = new List<XElement>();

            var cells = (report.Forms ?? new List<ReportForm>())
                .SelectMany(f => f.Cells ?? new List<ReportCell>())
                .Where(c => !string.IsNullOrWhiteSpace(c.ConceptQName));

            foreach (var cell in cells)
            {
                var localName = ExtractLocalName(cell.ConceptQName);
                TaxonomyElementInfo info;
                if (taxonomy.TryGetElement(localName, out info) && info.IsAbstract)
                    continue;

                var isInstant = info == null
                    || !string.Equals(info.PeriodType, "duration", StringComparison.OrdinalIgnoreCase);
                var contextId = contextFactory.GetOrCreate(report.Entity, report.Period, isInstant);

                string unitId = null;
                var isNumeric = cell.NumericValue.HasValue
                    || (info != null && IsNumericType(info.TypeName));

                if (!cell.IsNil && isNumeric)
                {
                    var measure = string.IsNullOrWhiteSpace(cell.UnitRef)
                        ? AppConstants.DefaultCurrencyUnit
                        : cell.UnitRef;
                    unitId = unitFactory.GetOrCreate(measure);
                }

                var factName = taxNs + localName;
                var fact = new XElement(factName,
                    new XAttribute("contextRef", contextId));

                if (unitId != null)
                    fact.Add(new XAttribute("unitRef", unitId));

                if (cell.IsNil)
                {
                    fact.Add(new XAttribute(xsi + "nil", "true"));
                }
                else if (cell.NumericValue.HasValue)
                {
                    var decimals = cell.Decimals ?? AppConstants.DefaultDecimals;
                    fact.Add(new XAttribute("decimals", decimals.ToString(CultureInfo.InvariantCulture)));
                    fact.Value = cell.NumericValue.Value.ToString(CultureInfo.InvariantCulture);
                }
                else
                {
                    fact.Value = cell.StringValue ?? string.Empty;
                }

                facts.Add(fact);
            }

            var root = new XElement(xbrli + "xbrl",
                new XAttribute(XNamespace.Xmlns + "xbrli", xbrli),
                new XAttribute(XNamespace.Xmlns + "link", link),
                new XAttribute(XNamespace.Xmlns + "xlink", xlink),
                new XAttribute(XNamespace.Xmlns + "xsi", xsi),
                new XAttribute(XNamespace.Xmlns + prefix, taxNs));

            var entryPoint = taxonomy.EntryPoint ?? "fin-entry.xsd";
            root.Add(new XElement(link + "schemaRef",
                new XAttribute(xlink + "type", "simple"),
                new XAttribute(xlink + "href", entryPoint)));

            foreach (var ctx in contextFactory.Contexts)
                root.Add(ctx);

            foreach (var unit in unitFactory.Units)
                root.Add(unit);

            foreach (var fact in facts)
                root.Add(fact);

            return new XDocument(new XDeclaration("1.0", "utf-8", null), root);
        }

        private static string ExtractLocalName(string qname)
        {
            if (string.IsNullOrEmpty(qname))
                return qname;
            var idx = qname.IndexOf(':');
            return idx >= 0 ? qname.Substring(idx + 1) : qname;
        }

        private static bool IsNumericType(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
                return false;
            return typeName.IndexOf("monetary", StringComparison.OrdinalIgnoreCase) >= 0
                   || typeName.IndexOf("decimal", StringComparison.OrdinalIgnoreCase) >= 0
                   || typeName.IndexOf("integer", StringComparison.OrdinalIgnoreCase) >= 0
                   || typeName.IndexOf("pure", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
