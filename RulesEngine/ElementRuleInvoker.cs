using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace SpearSoft.RulesEngine
{
    /// <summary>
    /// A rule added after SetupEach(...), checked against each element.
    /// </summary>
    internal interface IElementRule<T, E>
    {
        IRule Rule { get; }
        Severity Severity { get; }
        string ErrorCode { get; }
        ValidationResult Validate(ElementContext<T, E> context);
    }

    /// <summary>
    /// A value rule (IRule&lt;E&gt;): checks the element itself.
    /// </summary>
    internal sealed class ElementValueRule<T, E> : IElementRule<T, E>
    {
        private readonly IRule<E> _rule;

        public ElementValueRule(IRule<E> rule, Severity severity, string errorCode)
        {
            if (rule == null) throw new ArgumentNullException("rule");
            _rule = rule;
            Severity = severity;
            ErrorCode = errorCode;
        }

        public IRule Rule { get { return _rule; } }
        public Severity Severity { get; private set; }
        public string ErrorCode { get; private set; }

        public ValidationResult Validate(ElementContext<T, E> context)
        {
            return _rule.Validate(context.Value);
        }
    }

    /// <summary>
    /// A cross-field rule (IRule&lt;ElementContext&lt;T, E&gt;&gt;): sees the element, its index and its parent.
    /// </summary>
    internal sealed class ElementContextRule<T, E> : IElementRule<T, E>
    {
        private readonly IRule<ElementContext<T, E>> _rule;

        public ElementContextRule(IRule<ElementContext<T, E>> rule, Severity severity, string errorCode)
        {
            if (rule == null) throw new ArgumentNullException("rule");
            _rule = rule;
            Severity = severity;
            ErrorCode = errorCode;
        }

        public IRule Rule { get { return _rule; } }
        public Severity Severity { get; private set; }
        public string ErrorCode { get; private set; }

        public ValidationResult Validate(ElementContext<T, E> context)
        {
            return _rule.Validate(context);
        }
    }

    /// <summary>
    /// Runs the rules set up with SetupEach(o => o.Collection) against every element of the collection.
    /// </summary>
    /// <remarks>
    /// Errors are reported on the owning object and the collection expression (so <c>report.HasError(order, o => o.Tags)</c>
    /// and <c>GetErrorMessage(order, o => o.Tags)</c> work), with <see cref="ValidationError.PropertyPath"/> set to the
    /// element, e.g. <c>Tags[3]</c>. Elements are checked in order, each against all rules. With FieldShortCircuit each
    /// element is its own field: after an error on <c>Tags[1]</c> only Tags[1]'s remaining rules are skipped. If the
    /// collection itself already has an error (e.g. from <c>Setup(o => o.Tags).MustNotBeEmpty()</c>) it is skipped.
    /// </remarks>
    internal sealed class ElementRuleInvoker<T, E> : IRuleInvoker
    {
        private readonly EquatableExpression _collectionExpression;
        private readonly IValueResolver _collectionResolver;
        private readonly ICulpritResolver _culpritResolver;
        private readonly string _defaultPropertyPath;
        private readonly List<IElementRule<T, E>> _rules = new List<IElementRule<T, E>>();

        public ElementRuleInvoker(LambdaExpression collectionExpression, IValueResolver collectionResolver, ICulpritResolver culpritResolver)
        {
            if (collectionExpression == null) throw new ArgumentNullException("collectionExpression");
            if (collectionResolver == null) throw new ArgumentNullException("collectionResolver");
            if (culpritResolver == null) throw new ArgumentNullException("culpritResolver");
            _collectionExpression = new EquatableExpression(collectionExpression);
            _collectionResolver = collectionResolver;
            _culpritResolver = culpritResolver;
            _defaultPropertyPath = PropertyPaths.FromExpression(collectionExpression);
        }

        internal void AddRule(IElementRule<T, E> rule)
        {
            _rules.Add(rule);
        }

        public Type ParameterType
        {
            get { return typeof(T); }
        }

        public void Invoke(object value, IValidationReport report, ValidationReportDepth depth)
        {
            if (_rules.Count == 0 || IsFieldShortCircuited(value, report, depth)) return;

            //A null collection (or a null object on the way to it) has no elements to check. Use MustNotBeNull on Setup(...) for that.
            object collection;
            if (!_collectionResolver.TryGetValue(value, out collection) || collection == null) return;

            //Enumerate once: an IQueryable runs one query, a lazy sequence isn't re-evaluated per rule.
            var items = collection as IReadOnlyList<E> ?? ((IEnumerable<E>)collection).ToList();
            if (items.Count == 0) return;

            var parent = (T)value;
            var state = new Dictionary<object, object>();
            var contexts = new ElementContext<T, E>[items.Count];
            for (int i = 0; i < contexts.Length; i++)
            {
                contexts[i] = new ElementContext<T, E>(parent, items[i], i, items, state);
            }

            CulpritResult[] culprits = null;
            for (int i = 0; i < contexts.Length; i++)
            {
                foreach (var rule in _rules)
                {
                    var result = rule.Validate(contexts[i]);
                    if (result.IsValid) continue;

                    if (culprits == null) culprits = _culpritResolver.Resolve(parent).ToArray();
                    foreach (var culprit in culprits)
                    {
                        var path = PropertyPaths.Index(culprit.PropertyPath ?? _defaultPropertyPath, i);
                        report.AddError(new ValidationError(rule.Rule, culprit.Expression, result.Arguments, culprit.Value, parent, _collectionExpression,
                                                            rule.Severity, rule.ErrorCode, path));
                    }

                    if (rule.Severity != Severity.Error) continue;
                    if (depth == ValidationReportDepth.ShortCircuit) return;
                    //This element failed: skip its remaining rules, carry on with the next element.
                    if (depth == ValidationReportDepth.FieldShortCircuit) break;
                }
            }
        }

        private bool IsFieldShortCircuited(object value, IValidationReport report, ValidationReportDepth depth)
        {
            return depth == ValidationReportDepth.FieldShortCircuit && report.HasError(value, _collectionExpression);
        }
    }
}
