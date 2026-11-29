using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Fin.Core.Enums;
using Fin.Core.Models;

namespace Fin.Validation.Rules
{
    public sealed class ArithmeticBalanceRule : IRuleHandler
    {
        private const decimal Tolerance = 0.01m;

        public string RuleType => "ARITH_BALANCE";

        public ValidationFinding Evaluate(ValidationRule rule, IReadOnlyList<ReportForm> forms)
        {
            if (string.IsNullOrWhiteSpace(rule.Expression))
                return null;

            var parts = rule.Expression.Split(new[] { '=' }, 2);
            if (parts.Length != 2)
                return CreateFinding(rule, "Invalid ARITH_BALANCE expression.", null, null);

            var leftRef = ParseCellRef(parts[0].Trim());
            if (leftRef == null)
                return CreateFinding(rule, "Invalid left-hand cell reference.", null, null);

            var rightTokens = parts[1].Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            if (rightTokens.Length == 0)
                return CreateFinding(rule, "Invalid right-hand expression.", leftRef.FormCode, leftRef.CellRef);

            decimal leftValue;
            if (!TryGetNumeric(forms, leftRef, out leftValue))
                return CreateFinding(rule, "Left-hand cell value is missing.", leftRef.FormCode, leftRef.CellRef);

            decimal rightSum = 0m;
            foreach (var token in rightTokens)
            {
                var cellRef = ParseCellRef(token.Trim());
                if (cellRef == null)
                    return CreateFinding(rule, "Invalid right-hand cell reference: " + token.Trim(), leftRef.FormCode, leftRef.CellRef);

                decimal value;
                if (!TryGetNumeric(forms, cellRef, out value))
                    return CreateFinding(rule, "Right-hand cell value is missing: " + cellRef.CellRef, cellRef.FormCode, cellRef.CellRef);

                rightSum += value;
            }

            if (Math.Abs(leftValue - rightSum) > Tolerance)
            {
                var message = string.Format(
                    CultureInfo.InvariantCulture,
                    "Arithmetic balance failed: {0}={1} expected sum {2}.",
                    leftRef.CellRef,
                    leftValue,
                    rightSum);
                return CreateFinding(rule, message, leftRef.FormCode, leftRef.CellRef);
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
