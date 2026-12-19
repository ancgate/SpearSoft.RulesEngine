using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Linq.Expressions;
using SpearSoft.RulesEngine.Fluent;

namespace SpearSoft.RulesEngine
{
    public class ForClassEndIf<T, ENDIF> : IMustPassRule<ForClassEndIf<T, ENDIF>, T, T>, IFluentNode
    {
        private readonly FluentScope _fluentScope;

        internal ForClassEndIf(FluentScope fluentScope)
        {
            _fluentScope = fluentScope;
        }

        public SetupClassEndIf<T, R, ENDIF> Setup<R>(Expression<Func<T, R>> expression)
        {
            return BuilderHelper.CreateSetupNode<SetupClassEndIf<T, R, ENDIF>>(this, expression);
        }

        /// <summary>
        /// Sets up rules that run once per element of a collection (List&lt;T&gt;, T[], IReadOnlyList&lt;T&gt;, IQueryable&lt;T&gt;, ...).
        /// Errors get a property path like <c>Tags[3]</c>.
        /// </summary>
        public SetupEachClassEndIf<T, E, ENDIF> SetupEach<E>(Expression<Func<T, System.Collections.Generic.IEnumerable<E>>> expression)
        {
            return BuilderHelper.CreateSetupEachNode<SetupEachClassEndIf<T, E, ENDIF>, T, E>(this, expression);
        }

        public ForClassEndIf<T, ENDIF> MustPassRule(IRule<T> rule)
        {
            return BuilderHelper.CreateMustPassRule<T, ForClassEndIf<T, ENDIF>>(rule, _fluentScope, true);
        }

        public ForClassElseEndIf<T, ForClassEndIf<T, ENDIF>> If(Expression<Func<T, bool>> conditionalExpression)
        {
            return BuilderHelper.CreateIf<T, ForClassEndIf<T, ENDIF>>(_fluentScope, conditionalExpression);
        }

        public ENDIF EndIf()
        {
            return BuilderHelper.CreateEndIf<ENDIF>(_fluentScope);
        }

        FluentScope IFluentNode.FluentScope
        {
            get { return _fluentScope; }
        }

        object IFluentNode.GetSelf(FluentScope fluentScope)
        {
            return new ForClassEndIf<T, ENDIF>(fluentScope);
        }

    }
}
