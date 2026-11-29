using System;
using System.Collections.Generic;
using System.Xml.Linq;
using Fin.Core.Common;

namespace Fin.Xbrl.Generation
{
    public sealed class XbrlUnitFactory
    {
        private readonly Dictionary<string, string> _measureToId = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<XElement> _units = new List<XElement>();
        private int _counter;

        public IReadOnlyList<XElement> Units => _units;

        public string GetOrCreate(string measure)
        {
            if (string.IsNullOrWhiteSpace(measure))
                measure = AppConstants.DefaultCurrencyUnit;

            string id;
            if (_measureToId.TryGetValue(measure, out id))
                return id;

            _counter++;
            if (string.Equals(measure, "pure", StringComparison.OrdinalIgnoreCase))
                id = "u-pure";
            else if (string.Equals(measure, AppConstants.DefaultCurrencyUnit, StringComparison.OrdinalIgnoreCase)
                     || string.Equals(measure, "RUB", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(measure, "iso4217:RUB", StringComparison.OrdinalIgnoreCase))
                id = "u-rub";
            else
                id = "u-" + _counter;

            _measureToId[measure] = id;

            XNamespace xbrli = AppConstants.XbrlNamespace;
            XNamespace iso4217 = "http://www.xbrl.org/2003/iso4217";

            XElement measureElement;
            if (string.Equals(measure, "pure", StringComparison.OrdinalIgnoreCase))
            {
                measureElement = new XElement(xbrli + "measure", "pure");
            }
            else if (measure.StartsWith("iso4217:", StringComparison.OrdinalIgnoreCase))
            {
                var code = measure.Substring("iso4217:".Length);
                measureElement = new XElement(xbrli + "measure",
                    new XAttribute(XNamespace.Xmlns + "iso4217", iso4217),
                    "iso4217:" + code);
            }
            else if (string.Equals(measure, "RUB", StringComparison.OrdinalIgnoreCase))
            {
                measureElement = new XElement(xbrli + "measure",
                    new XAttribute(XNamespace.Xmlns + "iso4217", iso4217),
                    "iso4217:RUB");
            }
            else
            {
                measureElement = new XElement(xbrli + "measure", measure);
            }

            var unit = new XElement(xbrli + "unit",
                new XAttribute("id", id),
                measureElement);

            _units.Add(unit);
            return id;
        }
    }
}
