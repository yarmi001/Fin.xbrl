using System;
using System.Collections.Generic;
using Fin.Core.Models;
using Fin.Validation.Rules;

namespace Fin.Validation.Engine
{
    public sealed class RuleEvaluator
    {
        private readonly Dictionary<string, IRuleHandler> _handlers;

        public RuleEvaluator(IEnumerable<IRuleHandler> handlers)
        {
            _handlers = new Dictionary<string, IRuleHandler>(StringComparer.OrdinalIgnoreCase);
            if (handlers == null)
                return;

            foreach (var handler in handlers)
            {
                if (handler == null || string.IsNullOrWhiteSpace(handler.RuleType))
                    continue;
                _handlers[handler.RuleType] = handler;
            }
        }

        public RuleEvaluator()
            : this(new IRuleHandler[]
            {
                new ArithmeticBalanceRule(),
                new CrossFormConsistencyRule(),
                new RequiredCellRule()
            })
        {
        }

        public ValidationFinding Evaluate(ValidationRule rule, IReadOnlyList<ReportForm> forms)
        {
            if (rule == null)
                return null;

            IRuleHandler handler;
            if (!_handlers.TryGetValue(rule.RuleType ?? string.Empty, out handler))
            {
                return new ValidationFinding
                {
                    RuleId = rule.Id,
                    RuleCode = rule.Code,
                    Message = "Unknown rule type: " + rule.RuleType,
                    Severity = rule.Severity,
                    FormCode = rule.FormCode
                };
            }

            return handler.Evaluate(rule, forms);
        }
    }
}
