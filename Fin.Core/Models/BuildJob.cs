using System;
using Fin.Core.Enums;

namespace Fin.Core.Models
{
    public sealed class BuildJob
    {
        public long Id { get; set; }
        public Guid JobId { get; set; }
        public long ReportId { get; set; }
        public string JobType { get; set; }
        public BuildJobStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public string CreatedBy { get; set; }
        public string ErrorMessage { get; set; }
        public string NodeId { get; set; }
        public int Attempt { get; set; }
        public string PayloadJson { get; set; }
    }
}
