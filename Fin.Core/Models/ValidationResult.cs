using System;
using System.Collections.Generic;
using Fin.Core.Enums;

namespace Fin.Core.Models
{
    public sealed class ValidationResult
    {
        public long Id { get; set; }
        public long ReportId { get; set; }
        public Guid JobId { get; set; }
        public DateTime ExecutedAt { get; set; }
        public bool IsValid { get; set; }
        public List<ValidationFinding> Findings { get; set; } = new List<ValidationFinding>();
    }

    public sealed class ValidationFinding
    {
        public long RuleId { get; set; }
        public string RuleCode { get; set; }
        public string Message { get; set; }
        public ValidationSeverity Severity { get; set; }
        public string FormCode { get; set; }
        public string CellRef { get; set; }
    }
}
