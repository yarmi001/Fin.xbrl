using System.Runtime.Serialization;

namespace Fin.Contracts.Dto
{
    [DataContract(Namespace = "http://fin.xbrl/contracts/v1")]
    public sealed class ValidationFindingDto
    {
        [DataMember(Order = 1)]
        public long RuleId { get; set; }

        [DataMember(Order = 2)]
        public string RuleCode { get; set; }

        [DataMember(Order = 3)]
        public string Message { get; set; }

        [DataMember(Order = 4)]
        public string Severity { get; set; }

        [DataMember(Order = 5)]
        public string FormCode { get; set; }

        [DataMember(Order = 6)]
        public string CellRef { get; set; }
    }
}
