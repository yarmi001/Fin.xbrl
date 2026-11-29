using System;
using System.Collections.Generic;

namespace Fin.Core.Models
{
    public sealed class Taxonomy
    {
        public long Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Version { get; set; }
        public string EntryPointUri { get; set; }
        public string NamespaceUri { get; set; }
        public string NamespacePrefix { get; set; }
        public DateTime EffectiveFrom { get; set; }
        public List<TaxonomyElement> Elements { get; set; } = new List<TaxonomyElement>();
    }
}
