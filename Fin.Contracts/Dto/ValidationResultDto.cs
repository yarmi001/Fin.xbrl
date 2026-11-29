using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Fin.Contracts.Dto
{
    [DataContract(Namespace = "http://fin.xbrl/contracts/v1")]
    public sealed class ValidationResultDto
    {
        [DataMember(Order = 1)]
        public bool IsValid { get; set; }

        [DataMember(Order = 2)]
        public ValidationFindingDto[] Findings { get; set; }

        public ValidationResultDto()
        {
            Findings = new ValidationFindingDto[0];
        }
    }
}
