using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Fin.Core.Common;
using Fin.Xbrl.Taxonomy;

namespace Fin.Xbrl.Validation
{
    public sealed class InstanceValidator
    {
        public Result Validate(string instancePath, TaxonomyModel taxonomy)
        {
            if (string.IsNullOrWhiteSpace(instancePath))
                return Result.Fail("XBRL_PATH", "Instance path is required.");
            if (taxonomy == null)
                return Result.Fail("XBRL_TAXONOMY", "Taxonomy is required.");

            try
            {
                var doc = XDocument.Load(instancePath);
                XNamespace xbrli = AppConstants.XbrlNamespace;
                var root = doc.Root;
                if (root == null)
                    return Result.Fail("XBRL_EMPTY", "Instance document is empty.");

                var contexts = root.Elements(xbrli + "context")
                    .ToDictionary(e => (string)e.Attribute("id"), e => e, StringComparer.Ordinal);

                var units = new HashSet<string>(
                    root.Elements(xbrli + "unit").Select(e => (string)e.Attribute("id")),
                    StringComparer.Ordinal);

                var factKeys = new HashSet<string>(StringComparer.Ordinal);
                var errors = new List<string>();

                foreach (var fact in root.Elements().Where(e => e.Name != xbrli + "context"
                                                               && e.Name != xbrli + "unit"
                                                               && e.Name.LocalName != "schemaRef"))
                {
                    var concept = fact.Name.LocalName;
                    TaxonomyElementInfo info;
                    if (!taxonomy.TryGetElement(concept, out info))
                    {
                        errors.Add("Unknown concept: " + concept);
                        continue;
                    }

                    var contextRef = (string)fact.Attribute("contextRef");
                    if (string.IsNullOrEmpty(contextRef) || !contexts.ContainsKey(contextRef))
                    {
                        errors.Add("Missing or unknown contextRef for concept " + concept);
                        continue;
                    }

                    var context = contexts[contextRef];
                    var period = context.Element(xbrli + "period");
                    var hasInstant = period != null && period.Element(xbrli + "instant") != null;
                    var hasDuration = period != null
                                      && period.Element(xbrli + "startDate") != null
                                      && period.Element(xbrli + "endDate") != null;

                    if (!string.IsNullOrEmpty(info.PeriodType))
                    {
                        if (string.Equals(info.PeriodType, "instant", StringComparison.OrdinalIgnoreCase) && !hasInstant)
                            errors.Add("Period type mismatch for " + concept + ": expected instant.");
                        if (string.Equals(info.PeriodType, "duration", StringComparison.OrdinalIgnoreCase) && !hasDuration)
                            errors.Add("Period type mismatch for " + concept + ": expected duration.");
                    }

                    var unitRef = (string)fact.Attribute("unitRef");
                    var isNil = IsNil(fact);
                    var isNumeric = IsNumericType(info.TypeName) || fact.Attribute("decimals") != null;

                    if (isNumeric && !isNil)
                    {
                        if (string.IsNullOrEmpty(unitRef) || !units.Contains(unitRef))
                            errors.Add("Numeric fact missing unitRef: " + concept);
                    }

                    var key = concept + "|" + contextRef + "|" + (unitRef ?? string.Empty);
                    if (!factKeys.Add(key))
                        errors.Add("Duplicate fact: " + key);
                }

                if (errors.Count > 0)
                    return Result.Fail("XBRL_INVALID", string.Join("; ", errors));

                return Result.Ok();
            }
            catch (XbrlException ex)
            {
                return Result.Fail(ex.Code, ex.Message);
            }
            catch (Exception ex)
            {
                return Result.Fail("XBRL_VALIDATE", ex.Message);
            }
        }

        private static bool IsNil(XElement fact)
        {
            XNamespace xsi = "http://www.w3.org/2001/XMLSchema-instance";
            var nilAttr = fact.Attribute(xsi + "nil") ?? fact.Attribute("nil");
            return nilAttr != null && string.Equals(nilAttr.Value, "true", StringComparison.OrdinalIgnoreCase);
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
