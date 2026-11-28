using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace SpearSoft.RulesEngine.Fluent
{
    /// <summary>
    /// SetupEach(...) inside an If(...) block that can still take an Else(). Rules added here run once per element.
    /// </summary>
    public class SetupEachClassElseEndIf<T, E, ENDIF> : IMustPassRule<SetupEachClassElseEndIf<T, E, ENDIF>, ElementContext<T, E>, E>, IFluentNode
    {
        private readonly FluentScope _fluentScope;

        internal SetupEachClassElseEndIf(FluentScope fluentScope)
        {
            _fluentScope = fluentScope;
        }

        public SetupEachClassElseEndIf<T, E, ENDIF> MustPassRule(IRule<E> rule)
        {
            return BuilderHelper.CreateMustPassRule<E, SetupEachClassElseEndIf<T, E, ENDIF>>(rule, _fluentScope, false);
        }

        public SetupEachClassElseEndIf<T, E, ENDIF> MustPassRule(IRule<ElementContext<T, E>> rule)
        {
            return BuilderHelper.CreateMustPassRule<ElementContext<T, E>, SetupEachClassElseEndIf<T, E, ENDIF>>(rule, _fluentScope, true);
        }

        public SetupClassElseEndIf<T, R1, ENDIF> Setup<R1>(Expression<Func<T, R1>> expression)
        {
            return BuilderHelper.CreateSetupNode<SetupClassElseEndIf<T, R1, ENDIF>>(this, expression);
        }

        public SetupEachClassElseEndIf<T, E1, ENDIF> SetupEach<E1>(Expression<Func<T, IEnumerable<E1>>> expression)
        {
            return BuilderHelper.CreateSetupEachNode<SetupEachClassElseEndIf<T, E1, ENDIF>, T, E1>(this, expression);
        }

        public ForClassEndIf<T, ENDIF> Else()
        {
            return BuilderHelper.CreateElseNode<ForClassEndIf<T, ENDIF>>(_fluentScope);
        }

        public ForClassElseEndIf<T, ForClassElseEndIf<T, ENDIF>> If(Expression<Func<T, bool>> conditionalExpression)
        {
            return BuilderHelper.CreateIf<T, ForClassElseEndIf<T, ENDIF>>(_fluentScope, conditionalExpression);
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
            return new SetupEachClassElseEndIf<T, E, ENDIF>(fluentScope);
        }
    }
}
