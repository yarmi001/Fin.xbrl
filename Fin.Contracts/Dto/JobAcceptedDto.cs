using System;
using System.Runtime.Serialization;

namespace Fin.Contracts.Dto
{
    [DataContract(Namespace = "http://fin.xbrl/contracts/v1")]
    public sealed class JobAcceptedDto
    {
        [DataMember(Order = 1)]
        public Guid JobId { get; set; }

        [DataMember(Order = 2)]
        public long ReportId { get; set; }
    }
}
