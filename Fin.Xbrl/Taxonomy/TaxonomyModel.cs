using System;
using System.Collections.Generic;

namespace Fin.Xbrl.Taxonomy
{
    public sealed class TaxonomyElementInfo
    {
        public string Name { get; set; }
        public string PeriodType { get; set; }
        public string TypeName { get; set; }
        public bool IsAbstract { get; set; }
        public string Balance { get; set; }
    }

    public sealed class TaxonomyModel
    {
        public string TargetNamespace { get; set; }
        public string Prefix { get; set; }
        public string EntryPoint { get; set; }
        public Dictionary<string, TaxonomyElementInfo> Elements { get; private set; }

        public TaxonomyModel()
        {
            Elements = new Dictionary<string, TaxonomyElementInfo>(StringComparer.Ordinal);
        }

        public bool TryGetElement(string name, out TaxonomyElementInfo info)
        {
            return Elements.TryGetValue(name, out info);
        }
    }
}
