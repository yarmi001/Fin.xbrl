using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Fin.Core.Models;

namespace Fin.Validation.Rules
{
    public sealed class CrossFormConsistencyRule : IRuleHandler
    {
        private const decimal Tolerance = 0.01m;

        public string RuleType => "CROSS_FORM";

        public ValidationFinding Evaluate(ValidationRule rule, IReadOnlyList<ReportForm> forms)
        {
            if (string.IsNullOrWhiteSpace(rule.Expression))
                return null;

            var parts = rule.Expression.Split(new[] { '=' }, 2);
            if (parts.Length != 2)
                return CreateFinding(rule, "Invalid CROSS_FORM expression.", null, null);

            var left = ParseCellRef(parts[0].Trim());
            var right = ParseCellRef(parts[1].Trim());
            if (left == null || right == null)
                return CreateFinding(rule, "Invalid CROSS_FORM cell reference.", null, null);

            decimal leftValue;
            decimal rightValue;
            var leftOk = TryGetNumeric(forms, left, out leftValue);
            var rightOk = TryGetNumeric(forms, right, out rightValue);

            if (!leftOk || !rightOk)
            {
                return CreateFinding(
                    rule,
                    "Cross-form cell value is missing.",
                    left.FormCode,
                    left.CellRef);
            }

            if (Math.Abs(leftValue - rightValue) > Tolerance)
            {
                var message = string.Format(
                    CultureInfo.InvariantCulture,
                    "Cross-form inconsistency: {0}={1} vs {2}={3}.",
                    left.CellRef,
                    leftValue,
                    right.CellRef,
                    rightValue);
                return CreateFinding(rule, message, left.FormCode, left.CellRef);
            }

            return null;
        }

        private static bool TryGetNumeric(IReadOnlyList<ReportForm> forms, CellRef cellRef, out decimal value)
        {
            value = 0m;
            var cell = FindCell(forms, cellRef);
            if (cell == null || cell.IsNil || !cell.NumericValue.HasValue)
                return false;
            value = cell.NumericValue.Value;
            return true;
        }

        private static ReportCell FindCell(IReadOnlyList<ReportForm> forms, CellRef cellRef)
        {
            var form = forms.FirstOrDefault(f => string.Equals(f.FormCode, cellRef.FormCode, StringComparison.OrdinalIgnoreCase));
            if (form == null || form.Cells == null)
                return null;
            return form.Cells.FirstOrDefault(c =>
                string.Equals(c.RowCode, cellRef.RowCode, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(c.ColumnCode, cellRef.ColumnCode, StringComparison.OrdinalIgnoreCase));
        }

        private static CellRef ParseCellRef(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;
            var parts = text.Split(':');
            if (parts.Length != 3)
                return null;
            return new CellRef
            {
                FormCode = parts[0].Trim(),
                RowCode = parts[1].Trim(),
                ColumnCode = parts[2].Trim(),
                CellRef = text
            };
        }

        private static ValidationFinding CreateFinding(ValidationRule rule, string message, string formCode, string cellRef)
        {
            return new ValidationFinding
            {
                RuleId = rule.Id,
                RuleCode = rule.Code,
                Message = message,
                Severity = rule.Severity,
                FormCode = formCode ?? rule.FormCode,
                CellRef = cellRef
            };
        }

        private sealed class CellRef
        {
            public string FormCode { get; set; }
            public string RowCode { get; set; }
            public string ColumnCode { get; set; }
            public string CellRef { get; set; }
        }
    }
}
