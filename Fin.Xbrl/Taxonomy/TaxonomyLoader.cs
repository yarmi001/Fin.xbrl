using System;
using System.Xml.Linq;
using Fin.Core.Models;

namespace Fin.Xbrl.Taxonomy
{
    public sealed class TaxonomyLoader
    {
        public TaxonomyModel Load(Fin.Core.Models.Taxonomy taxonomy)
        {
            if (taxonomy == null)
                throw new ArgumentNullException(nameof(taxonomy));

            var model = new TaxonomyModel
            {
                TargetNamespace = taxonomy.NamespaceUri,
                Prefix = taxonomy.NamespacePrefix,
                EntryPoint = taxonomy.EntryPointUri
            };

            if (taxonomy.Elements != null)
            {
                foreach (var el in taxonomy.Elements)
                {
                    if (string.IsNullOrWhiteSpace(el.Name))
                        continue;

                    model.Elements[el.Name] = new TaxonomyElementInfo
                    {
                        Name = el.Name,
                        PeriodType = el.PeriodType,
                        TypeName = el.TypeName,
                        IsAbstract = el.IsAbstract,
                        Balance = el.Balance
                    };
                }
            }

            return model;
        }

        public TaxonomyModel LoadFromXsd(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Path is required.", nameof(path));

            var doc = XDocument.Load(path);
            XNamespace xs = "http://www.w3.org/2001/XMLSchema";

            var schema = doc.Root;
            var model = new TaxonomyModel
            {
                EntryPoint = path,
                TargetNamespace = schema != null ? (string)schema.Attribute("targetNamespace") : null,
                Prefix = null
            };

            if (schema == null)
                return model;

            foreach (var el in schema.Descendants(xs + "element"))
            {
                var name = (string)el.Attribute("name");
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                var typeName = (string)el.Attribute("type");
                var substitutionGroup = (string)el.Attribute("substitutionGroup");
                var isAbstract = string.Equals((string)el.Attribute("abstract"), "true", StringComparison.OrdinalIgnoreCase);

                string periodType = null;
                string balance = null;
                foreach (var attr in el.Attributes())
                {
                    var local = attr.Name.LocalName;
                    if (string.Equals(local, "periodType", StringComparison.OrdinalIgnoreCase))
                        periodType = attr.Value;
                    else if (string.Equals(local, "balance", StringComparison.OrdinalIgnoreCase))
                        balance = attr.Value;
                }

                if (string.IsNullOrEmpty(periodType) && !string.IsNullOrEmpty(substitutionGroup))
                {
                    // keep null; periodType comes from xbrli attribute when present
                }

                model.Elements[name] = new TaxonomyElementInfo
                {
                    Name = name,
                    TypeName = typeName,
                    PeriodType = periodType,
                    IsAbstract = isAbstract,
                    Balance = balance
                };
            }

            return model;
        }
    }
}
