using Fin.Core.Enums;

namespace Fin.Core.Models
{
    public sealed class ValidationRule
    {
        public long Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Expression { get; set; }
        public string RuleType { get; set; }
        public ValidationSeverity Severity { get; set; }
        public string FormCode { get; set; }
        public string DependsOn { get; set; }
        public bool IsActive { get; set; }
        public int Priority { get; set; }
    }
}
