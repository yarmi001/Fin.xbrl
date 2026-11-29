namespace Fin.Core.Models
{
    public sealed class TaxonomyElement
    {
        public long Id { get; set; }
        public long TaxonomyId { get; set; }
        public string Name { get; set; }
        public string QName { get; set; }
        public string TypeName { get; set; }
        public string PeriodType { get; set; }
        public string Balance { get; set; }
        public bool IsAbstract { get; set; }
        public bool IsNillable { get; set; }
        public string SubstitutionGroup { get; set; }
    }
}
