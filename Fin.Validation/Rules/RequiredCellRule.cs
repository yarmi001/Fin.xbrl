using System;
using System.Collections.Generic;
using System.Linq;
using Fin.Core.Models;

namespace Fin.Validation.Rules
{
    public sealed class RequiredCellRule : IRuleHandler
    {
        public string RuleType => "REQUIRED_CELL";

        public ValidationFinding Evaluate(ValidationRule rule, IReadOnlyList<ReportForm> forms)
        {
            if (string.IsNullOrWhiteSpace(rule.Expression))
                return null;

            var parts = rule.Expression.Trim().Split(':');
            if (parts.Length != 3)
            {
                return new ValidationFinding
                {
                    RuleId = rule.Id,
                    RuleCode = rule.Code,
                    Message = "Invalid REQUIRED_CELL expression.",
                    Severity = rule.Severity,
                    FormCode = rule.FormCode,
                    CellRef = rule.Expression
                };
            }

            var formCode = parts[0].Trim();
            var rowCode = parts[1].Trim();
            var colCode = parts[2].Trim();
            var cellRef = rule.Expression.Trim();

            var form = forms.FirstOrDefault(f => string.Equals(f.FormCode, formCode, StringComparison.OrdinalIgnoreCase));
            ReportCell cell = null;
            if (form != null && form.Cells != null)
            {
                cell = form.Cells.FirstOrDefault(c =>
                    string.Equals(c.RowCode, rowCode, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(c.ColumnCode, colCode, StringComparison.OrdinalIgnoreCase));
            }

            var hasValue = cell != null
                && !cell.IsNil
                && (cell.NumericValue.HasValue || !string.IsNullOrEmpty(cell.StringValue));

            if (!hasValue)
            {
                return new ValidationFinding
                {
                    RuleId = rule.Id,
                    RuleCode = rule.Code,
                    Message = "Required cell is missing or nil: " + cellRef,
                    Severity = rule.Severity,
                    FormCode = formCode,
                    CellRef = cellRef
                };
            }

            return null;
        }
    }
}
