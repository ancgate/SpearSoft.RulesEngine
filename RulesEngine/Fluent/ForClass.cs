using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Linq.Expressions;

namespace SpearSoft.RulesEngine.Fluent
{
    public class ForClass<T> : IMustPassRule<ForClass<T>, T, T>, IFluentNode
    {
        private readonly FluentScope _fluentScope;

        internal ForClass(FluentScope fluentScope)
        {
            _fluentScope = fluentScope;
        }

        public SetupClass<T, R> Setup<R>(Expression<Func<T, R>> expression)
        {
            return BuilderHelper.CreateSetupNode<SetupClass<T, R>>(this, expression);
        }

        /// <summary>
        /// Sets up rules that run once per element of a collection (List&lt;T&gt;, T[], IReadOnlyList&lt;T&gt;, IQueryable&lt;T&gt;, ...).
        /// Errors get a property path like <c>Tags[3]</c>.
        /// </summary>
        public SetupEachClass<T, E> SetupEach<E>(Expression<Func<T, System.Collections.Generic.IEnumerable<E>>> expression)
        {
            return BuilderHelper.CreateSetupEachNode<SetupEachClass<T, E>, T, E>(this, expression);
        }

        public ForClass<T> MustPassRule(IRule<T> rule)
        {
            return BuilderHelper.CreateMustPassRule<T, ForClass<T>>(rule, _fluentScope, true);
        }

        public ForClassElseEndIf<T, ForClass<T>> If(Expression<Func<T, bool>> conditionalExpression)
        {
            return BuilderHelper.CreateIf<T, ForClass<T>>(_fluentScope, conditionalExpression);
        }

        FluentScope IFluentNode.FluentScope
        {
            get { return _fluentScope; }
        }
        object IFluentNode.GetSelf(FluentScope fluentScope)
        {
            return new ForClass<T>(fluentScope);
        }

    }
}
