using System.Runtime.Serialization;

namespace Fin.Contracts.Dto
{
    [DataContract(Namespace = "http://fin.xbrl/contracts/v1")]
    public sealed class XbrlExportResultDto
    {
        [DataMember(Order = 1)]
        public bool Success { get; set; }

        [DataMember(Order = 2)]
        public string FilePath { get; set; }

        [DataMember(Order = 3)]
        public string Error { get; set; }
    }
}
