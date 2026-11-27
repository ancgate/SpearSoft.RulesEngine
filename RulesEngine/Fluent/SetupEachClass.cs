using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace SpearSoft.RulesEngine.Fluent
{
    /// <summary>
    /// Returned by <c>SetupEach(o => o.Collection)</c>. Rules added here run once per element.
    /// </summary>
    /// <example>
    /// <code>
    /// builder.For&lt;Order&gt;()
    ///     .SetupEach(o => o.Tags)            // List&lt;T&gt;, T[], IReadOnlyList&lt;T&gt;, IQueryable&lt;T&gt;, ...
    ///         .MustNotBeNullOrEmpty()        // reported as "Tags[3]"
    ///         .MustBeUnique()
    ///     .Setup(o => o.Name)
    ///         .MustNotBeNull();
    /// </code>
    /// </example>
    public class SetupEachClass<T, E> : IMustPassRule<SetupEachClass<T, E>, ElementContext<T, E>, E>, IFluentNode
    {
        private readonly FluentScope _fluentScope;

        internal SetupEachClass(FluentScope fluentScope)
        {
            _fluentScope = fluentScope;
        }

        public SetupEachClass<T, E> MustPassRule(IRule<E> rule)
        {
            return BuilderHelper.CreateMustPassRule<E, SetupEachClass<T, E>>(rule, _fluentScope, false);
        }

        public SetupEachClass<T, E> MustPassRule(IRule<ElementContext<T, E>> rule)
        {
            return BuilderHelper.CreateMustPassRule<ElementContext<T, E>, SetupEachClass<T, E>>(rule, _fluentScope, true);
        }

        public SetupClass<T, R1> Setup<R1>(Expression<Func<T, R1>> expression)
        {
            return BuilderHelper.CreateSetupNode<SetupClass<T, R1>>(this, expression);
        }

        public SetupEachClass<T, E1> SetupEach<E1>(Expression<Func<T, IEnumerable<E1>>> expression)
        {
            return BuilderHelper.CreateSetupEachNode<SetupEachClass<T, E1>, T, E1>(this, expression);
        }

        public ForClassElseEndIf<T, ForClass<T>> If(Expression<Func<T, bool>> conditionalExpression)
        {
            return BuilderHelper.CreateIf<T, ForClass<T>>(_fluentScope, conditionalExpression);
        }

        public ForClass<T> EndSetup()
        {
            return new ForClass<T>(BuilderHelper.CreateEndSetupScope(_fluentScope));
        }

        FluentScope IFluentNode.FluentScope
        {
            get { return _fluentScope; }
        }

        object IFluentNode.GetSelf(FluentScope fluentScope)
        {
            return new SetupEachClass<T, E>(fluentScope);
        }
    }
}
