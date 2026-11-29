using System;
using System.Runtime.Serialization;

namespace Fin.Contracts.Dto
{
    [DataContract(Namespace = "http://fin.xbrl/contracts/v1")]
    public sealed class JobStatusDto
    {
        [DataMember(Order = 1)]
        public Guid JobId { get; set; }

        [DataMember(Order = 2)]
        public string Status { get; set; }

        [DataMember(Order = 3)]
        public string ErrorMessage { get; set; }

        [DataMember(Order = 4)]
        public DateTime? FinishedAt { get; set; }
    }
}
