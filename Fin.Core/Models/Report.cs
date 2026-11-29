using System;
using System.Collections.Generic;
using Fin.Core.Enums;

namespace Fin.Core.Models
{
    public sealed class Report
    {
        public long Id { get; set; }
        public Guid ExternalId { get; set; }
        public string Code { get; set; }
        public string Title { get; set; }
        public long EntityId { get; set; }
        public Entity Entity { get; set; }
        public long PeriodId { get; set; }
        public Period Period { get; set; }
        public long TaxonomyId { get; set; }
        public Taxonomy Taxonomy { get; set; }
        public ReportStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string CreatedBy { get; set; }
        public List<ReportForm> Forms { get; set; } = new List<ReportForm>();
    }
}
