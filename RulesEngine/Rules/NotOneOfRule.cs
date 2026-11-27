using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Linq.Expressions;

namespace SpearSoft.RulesEngine.Rules
{
    /// <summary>
    /// Message arguments: {0} the forbidden values ("a, b, c"), {1} the value that failed.
    /// An IQueryable source is checked with a query (Queryable.Contains) unless a custom comparer is given.
    /// </summary>
    public class NotOneOfRule<R>
        : IRule<R>
    {
        ValueSet<R> _values;

        public NotOneOfRule(IEnumerable<R> values)
            : this (values, EqualityComparer<R>.Default)
        {
        }

        public NotOneOfRule(IEnumerable<R> values, IEqualityComparer<R> comparer)
        {
            if (comparer == null) throw new System.ArgumentNullException("comparer");
            if (values == null) throw new System.ArgumentNullException("values");
            _values = new ValueSet<R>(values, comparer);
        }

        public ValidationResult Validate(R value)
        {
            if (!_values.Contains(value))
                return ValidationResult.Success;
            else
                return ValidationResult.Fail(_values.Describe(), value);
        }

        public string RuleKind
        {
            get { return RuleKinds.NotOneOfRule; }
        }
    }
}
