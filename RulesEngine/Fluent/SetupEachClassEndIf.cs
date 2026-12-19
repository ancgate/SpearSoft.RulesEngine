using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace SpearSoft.RulesEngine.Fluent
{
    /// <summary>
    /// SetupEach(...) inside an If(...) or Else() block. Rules added here run once per element.
    /// </summary>
    public class SetupEachClassEndIf<T, E, ENDIF> : IMustPassRule<SetupEachClassEndIf<T, E, ENDIF>, ElementContext<T, E>, E>, IFluentNode
    {
        private readonly FluentScope _fluentScope;

        internal SetupEachClassEndIf(FluentScope fluentScope)
        {
            _fluentScope = fluentScope;
        }

        public SetupEachClassEndIf<T, E, ENDIF> MustPassRule(IRule<E> rule)
        {
            return BuilderHelper.CreateMustPassRule<E, SetupEachClassEndIf<T, E, ENDIF>>(rule, _fluentScope, false);
        }

        public SetupEachClassEndIf<T, E, ENDIF> MustPassRule(IRule<ElementContext<T, E>> rule)
        {
            return BuilderHelper.CreateMustPassRule<ElementContext<T, E>, SetupEachClassEndIf<T, E, ENDIF>>(rule, _fluentScope, true);
        }

        public SetupClassEndIf<T, R1, ENDIF> Setup<R1>(Expression<Func<T, R1>> expression)
        {
            return BuilderHelper.CreateSetupNode<SetupClassEndIf<T, R1, ENDIF>>(this, expression);
        }

        public SetupEachClassEndIf<T, E1, ENDIF> SetupEach<E1>(Expression<Func<T, IEnumerable<E1>>> expression)
        {
            return BuilderHelper.CreateSetupEachNode<SetupEachClassEndIf<T, E1, ENDIF>, T, E1>(this, expression);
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
            return new SetupEachClassEndIf<T, E, ENDIF>(fluentScope);
        }
    }
}
