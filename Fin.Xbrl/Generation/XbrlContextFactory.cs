using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;
using Fin.Core.Common;
using Fin.Core.Models;

namespace Fin.Xbrl.Generation
{
    public sealed class XbrlContextFactory
    {
        private readonly Dictionary<string, string> _keyToId = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<XElement> _contexts = new List<XElement>();
        private int _counter;

        public IReadOnlyList<XElement> Contexts => _contexts;

        public string GetOrCreate(Entity entity, Period period, bool forceInstant)
        {
            if (entity == null)
                throw new ArgumentNullException(nameof(entity));
            if (period == null)
                throw new ArgumentNullException(nameof(period));

            var isInstant = forceInstant || period.IsInstant;
            var identifier = !string.IsNullOrEmpty(entity.Inn) ? entity.Inn : entity.Code;
            var scheme = !string.IsNullOrEmpty(entity.IdentifierScheme)
                ? entity.IdentifierScheme
                : "http://www.nalog.ru";

            string key;
            if (isInstant)
            {
                key = string.Format(
                    CultureInfo.InvariantCulture,
                    "I|{0}|{1}|{2:yyyy-MM-dd}",
                    scheme,
                    identifier,
                    period.InstantDate);
            }
            else
            {
                key = string.Format(
                    CultureInfo.InvariantCulture,
                    "D|{0}|{1}|{2:yyyy-MM-dd}|{3:yyyy-MM-dd}",
                    scheme,
                    identifier,
                    period.StartDate,
                    period.EndDate);
            }

            string id;
            if (_keyToId.TryGetValue(key, out id))
                return id;

            _counter++;
            id = "c-" + _counter.ToString(CultureInfo.InvariantCulture);
            _keyToId[key] = id;

            XNamespace xbrli = AppConstants.XbrlNamespace;
            XElement periodElement;
            if (isInstant)
            {
                periodElement = new XElement(xbrli + "period",
                    new XElement(xbrli + "instant", period.InstantDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
            }
            else
            {
                periodElement = new XElement(xbrli + "period",
                    new XElement(xbrli + "startDate", period.StartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                    new XElement(xbrli + "endDate", period.EndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
            }

            var context = new XElement(xbrli + "context",
                new XAttribute("id", id),
                new XElement(xbrli + "entity",
                    new XElement(xbrli + "identifier",
                        new XAttribute("scheme", scheme),
                        identifier)),
                periodElement);

            _contexts.Add(context);
            return id;
        }
    }
}
