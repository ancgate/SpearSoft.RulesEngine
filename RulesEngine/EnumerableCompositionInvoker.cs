using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Linq.Expressions;
using System.Collections;

namespace SpearSoft.RulesEngine
{
    public class EnumerableCompositionInvoker<T, R> : IRuleInvoker
        where R : IEnumerable
    {
        Func<T, R> _compiledExpression;
        EquatableExpression _enumerableCompositionExpression;
        IEngine _rulesEngine;
        string _propertyPath;
        public EnumerableCompositionInvoker(IEngine rulesEngine, Expression<Func<T, R>> enumerableCompositionExpression)
        {
            _rulesEngine = rulesEngine;
            _compiledExpression = enumerableCompositionExpression.Compile();
            _enumerableCompositionExpression = new EquatableExpression(enumerableCompositionExpression);
            _propertyPath = PropertyPaths.FromExpression(enumerableCompositionExpression);
        }
        public void Invoke(object value, IValidationReport report, ValidationReportDepth depth)
        {
            if (depth == ValidationReportDepth.FieldShortCircuit && report.HasError(value, _enumerableCompositionExpression))
            {
                return;
            }

            IEnumerable enumerableToValidate = _compiledExpression.Invoke((T)value);
            if (enumerableToValidate != null)
            {
                int index = 0;
                foreach (object objToValidate in enumerableToValidate)
                {
                    //Errors on elements get a path like "Lines[2].Quantity".
                    _rulesEngine.Validate(objToValidate, PropertyPathPrefixReport.Wrap(report, PropertyPaths.Index(_propertyPath, index++)), depth);
                    if (report.HasErrors && (depth == ValidationReportDepth.ShortCircuit))
                    {
                        return;
                    }
                }
            }
        }

        public Type ParameterType
        {
            get { return typeof(T); }
        }

    }
}
