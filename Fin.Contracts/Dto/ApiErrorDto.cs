using System.Runtime.Serialization;

namespace Fin.Contracts.Dto
{
    [DataContract(Namespace = "http://fin.xbrl/contracts/v1")]
    public sealed class ApiErrorDto
    {
        [DataMember(Order = 1)]
        public string Code { get; set; }

        [DataMember(Order = 2)]
        public string Message { get; set; }

        [DataMember(Order = 3)]
        public string Detail { get; set; }
    }
}
