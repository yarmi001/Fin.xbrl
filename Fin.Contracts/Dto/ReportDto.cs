using System;
using System.Runtime.Serialization;

namespace Fin.Contracts.Dto
{
    [DataContract(Namespace = "http://fin.xbrl/contracts/v1")]
    public sealed class ReportDto
    {
        [DataMember(Order = 1)]
        public long Id { get; set; }

        [DataMember(Order = 2)]
        public Guid ExternalId { get; set; }

        [DataMember(Order = 3)]
        public string Code { get; set; }

        [DataMember(Order = 4)]
        public string Title { get; set; }

        [DataMember(Order = 5)]
        public long EntityId { get; set; }

        [DataMember(Order = 6)]
        public long PeriodId { get; set; }

        [DataMember(Order = 7)]
        public long TaxonomyId { get; set; }

        [DataMember(Order = 8)]
        public string Status { get; set; }

        [DataMember(Order = 9)]
        public DateTime CreatedAt { get; set; }

        [DataMember(Order = 10)]
        public DateTime? UpdatedAt { get; set; }

        [DataMember(Order = 11)]
        public string CreatedBy { get; set; }

        [DataMember(Order = 12)]
        public System.Collections.Generic.List<ReportFormDto> Forms { get; set; }
    }
}
