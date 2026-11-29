namespace Fin.Core.Models
{
    public sealed class ReportCell
    {
        public long Id { get; set; }
        public long FormId { get; set; }
        public string RowCode { get; set; }
        public string ColumnCode { get; set; }
        public string ConceptQName { get; set; }
        public decimal? NumericValue { get; set; }
        public string StringValue { get; set; }
        public int? Decimals { get; set; }
        public string UnitRef { get; set; }
        public string ContextRef { get; set; }
        public bool IsNil { get; set; }
    }
}
