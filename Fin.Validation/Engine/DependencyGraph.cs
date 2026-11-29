using System;
using System.Collections.Generic;
using System.Linq;
using Fin.Core.Common;
using Fin.Core.Models;

namespace Fin.Validation.Engine
{
    public sealed class DependencyGraph
    {
        private readonly Dictionary<string, ValidationRule> _rulesByCode;
        private readonly Dictionary<string, List<string>> _adjacency;
        private readonly Dictionary<string, int> _inDegree;

        public DependencyGraph(IEnumerable<ValidationRule> rules)
        {
            _rulesByCode = new Dictionary<string, ValidationRule>(StringComparer.OrdinalIgnoreCase);
            _adjacency = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            _inDegree = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var rule in rules)
            {
                if (string.IsNullOrWhiteSpace(rule.Code))
                    continue;

                _rulesByCode[rule.Code] = rule;
                if (!_adjacency.ContainsKey(rule.Code))
                    _adjacency[rule.Code] = new List<string>();
                if (!_inDegree.ContainsKey(rule.Code))
                    _inDegree[rule.Code] = 0;
            }

            foreach (var rule in _rulesByCode.Values)
            {
                if (string.IsNullOrWhiteSpace(rule.DependsOn))
                    continue;

                var deps = rule.DependsOn.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var raw in deps)
                {
                    var dep = raw.Trim();
                    if (string.IsNullOrEmpty(dep))
                        continue;

                    if (!_rulesByCode.ContainsKey(dep))
                        continue;

                    if (!_adjacency.ContainsKey(dep))
                        _adjacency[dep] = new List<string>();

                    _adjacency[dep].Add(rule.Code);
                    _inDegree[rule.Code] = _inDegree[rule.Code] + 1;
                }
            }
        }

        public IReadOnlyList<IReadOnlyList<ValidationRule>> GetLevels()
        {
            var inDegree = new Dictionary<string, int>(_inDegree, StringComparer.OrdinalIgnoreCase);
            var levels = new List<IReadOnlyList<ValidationRule>>();
            var remaining = new HashSet<string>(_rulesByCode.Keys, StringComparer.OrdinalIgnoreCase);

            while (remaining.Count > 0)
            {
                var ready = remaining.Where(c => inDegree[c] == 0).OrderBy(c => _rulesByCode[c].Priority).ThenBy(c => c).ToList();
                if (ready.Count == 0)
                    throw new ValidationException("Circular dependency detected among validation rules.");

                var level = new List<ValidationRule>(ready.Count);
                foreach (var code in ready)
                {
                    level.Add(_rulesByCode[code]);
                    remaining.Remove(code);

                    List<string> dependents;
                    if (_adjacency.TryGetValue(code, out dependents))
                    {
                        foreach (var dep in dependents)
                        {
                            if (remaining.Contains(dep))
                                inDegree[dep] = inDegree[dep] - 1;
                        }
                    }
                }

                levels.Add(level);
            }

            return levels;
        }
    }
}
