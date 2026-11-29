using System.Collections.Generic;
using Fin.Core.Models;

namespace Fin.Validation.Rules
{
    public interface IRuleHandler
    {
        string RuleType { get; }
        ValidationFinding Evaluate(ValidationRule rule, IReadOnlyList<ReportForm> forms);
    }
}
