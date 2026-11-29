using System.Runtime.Serialization;

namespace Fin.Contracts.Dto
{
    [DataContract(Namespace = "http://fin.xbrl/contracts/v1")]
    public sealed class ReportCellDto
    {
        [DataMember(Order = 1)]
        public long Id { get; set; }

        [DataMember(Order = 2)]
        public string RowCode { get; set; }

        [DataMember(Order = 3)]
        public string ColumnCode { get; set; }

        [DataMember(Order = 4)]
        public string ConceptQName { get; set; }

        [DataMember(Order = 5)]
        public decimal? NumericValue { get; set; }

        [DataMember(Order = 6)]
        public string StringValue { get; set; }

        [DataMember(Order = 7)]
        public int? Decimals { get; set; }

        [DataMember(Order = 8)]
        public bool IsNil { get; set; }
    }
}
