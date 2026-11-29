using System.Runtime.Serialization;

namespace Fin.Contracts.Dto
{
    [DataContract(Namespace = "http://fin.xbrl/contracts/v1")]
    public sealed class ReportFormDto
    {
        [DataMember(Order = 1)]
        public long Id { get; set; }

        [DataMember(Order = 2)]
        public string FormCode { get; set; }

        [DataMember(Order = 3)]
        public string Title { get; set; }

        [DataMember(Order = 4)]
        public int Ordinal { get; set; }

        [DataMember(Order = 5)]
        public int CellCount { get; set; }

        [DataMember(Order = 6)]
        public System.Collections.Generic.List<ReportCellDto> Cells { get; set; }
    }
}
