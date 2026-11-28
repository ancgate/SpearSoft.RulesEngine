using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace SpearSoft.RulesEngine.Fluent
{
    /// <summary>
    /// Stored on the scope created by SetupEach(...) and inherited by the rules after it, until the next Setup/If/EndIf.
    /// Knows the element types statically, so registering rules needs no reflection.
    /// </summary>
    internal interface IEachGroup
    {
        /// <summary>
        /// The expression cross-field rules use as "the value": x => x.Value, typed Expression&lt;Func&lt;ElementContext&lt;T, E&gt;, E&gt;&gt;.
        /// </summary>
        LambdaExpression ValueExpression { get; }

        IRuleInvoker CreateInvoker(FluentBuilderToken token);

        void AddRule(IRuleInvoker invoker, IRule rule, bool isCrossField, Severity severity, string errorCode);
    }

    internal sealed class EachGroup<T, E> : IEachGroup
    {
        private static readonly Expression<Func<ElementContext<T, E>, E>> _valueExpression = x => x.Value;
        private readonly Expression<Func<T, IEnumerable<E>>> _collectionExpression;

        public EachGroup(Expression<Func<T, IEnumerable<E>>> collectionExpression)
        {
            if (collectionExpression == null) throw new ArgumentNullException("collectionExpression");
            _collectionExpression = collectionExpression;
        }

        public LambdaExpression ValueExpression
        {
            get { return _valueExpression; }
        }

        public IRuleInvoker CreateInvoker(FluentBuilderToken token)
        {
            return new ElementRuleInvoker<T, E>(
                _collectionExpression,
                token.ValueResolverFactory.CreateResolver(_collectionExpression),
                token.CulpritResolverFactory.Create(null, _collectionExpression));
        }

        public void AddRule(IRuleInvoker invoker, IRule rule, bool isCrossField, Severity severity, string errorCode)
        {
            var elementInvoker = (ElementRuleInvoker<T, E>)invoker;
            if (isCrossField)
                elementInvoker.AddRule(new ElementContextRule<T, E>((IRule<ElementContext<T, E>>)rule, severity, errorCode));
            else
                elementInvoker.AddRule(new ElementValueRule<T, E>((IRule<E>)rule, severity, errorCode));
        }
    }
}
