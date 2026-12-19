using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Linq.Expressions;
using System.Reflection;

namespace SpearSoft.RulesEngine
{
    public class ValidationError
    {
        private IRule _rule;
        private EquatableExpression _expression;
        private object[] _validationArguments;
        private object _value;
        private object _originatingValue;
        private EquatableExpression _originatingExpression;
        private Severity _severity;
        private string _errorCode;
        private string _propertyPath;

        /// <summary>
        /// Gets Rule
        /// </summary>
        public IRule Rule
        {
            get { return _rule; }
        }

        /// <summary>
        /// Gets Expression
        /// </summary>
        public EquatableExpression Expression
        {
            get { return _expression; }
        }

        /// <summary>
        /// Gets ValidationArguments
        /// </summary>
        public object[] ValidationArguments
        {
            get { return _validationArguments; }
        }

        /// <summary>
        /// Gets Value
        /// </summary>
        public object Value
        {
            get { return _value; }
        }

        public object OriginatingValue
        {
            get { return _originatingValue; }
        }

        public EquatableExpression OriginatingExpression
        {
            get { return _originatingExpression; }
        }

        /// <summary>
        /// Gets the severity set with <c>.WithSeverity(...)</c>. Defaults to <see cref="RulesEngine.Severity.Error"/>.
        /// </summary>
        public Severity Severity
        {
            get { return _severity; }
        }

        /// <summary>
        /// Gets the error code set with <c>.WithErrorCode(...)</c>. Defaults to the rule's <see cref="IRule.RuleKind"/>.
        /// </summary>
        public string ErrorCode
        {
            get { return _errorCode; }
        }

        /// <summary>
        /// Gets the path of the failing property relative to the object passed to Validate,
        /// e.g. <c>Customer.Name</c> or <c>Lines[2].Quantity</c>. Empty for rules on the object itself.
        /// </summary>
        public string PropertyPath
        {
            get { return _propertyPath; }
        }

        public ValidationError(IRule rule, EquatableExpression expression, object[] validationArguments, object value, object originatingValue, EquatableExpression originatingExpression)
            : this(rule, expression, validationArguments, value, originatingValue, originatingExpression, Severity.Error, null, null)
        {
        }

        /// <param name="errorCode">Error code. Null means the rule's <see cref="IRule.RuleKind"/>.</param>
        /// <param name="propertyPath">Property path. Null means the path of <paramref name="originatingExpression"/> (or <paramref name="expression"/> when that is null).</param>
        public ValidationError(IRule rule, EquatableExpression expression, object[] validationArguments, object value, object originatingValue, EquatableExpression originatingExpression,
            Severity severity, string errorCode, string propertyPath)
        {
            if (validationArguments == null) throw new System.ArgumentNullException("validationArguments");
            if (value == null) throw new System.ArgumentNullException("value");
            if (expression == null) throw new System.ArgumentNullException("cachedExpression");
            if (rule == null) throw new System.ArgumentNullException("rule");

            _rule = rule;
            _expression = expression;
            _validationArguments = validationArguments;
            _value = value;
            _originatingValue = originatingValue;
            _originatingExpression = originatingExpression;
            _severity = severity;
            _errorCode = errorCode ?? rule.RuleKind;
            _propertyPath = propertyPath ?? PropertyPaths.FromExpression((originatingExpression ?? expression).Expression);
        }

        /// <summary>
        /// For an error reported by a SetupEach rule, the index of the failing element; -1 otherwise.
        /// Lets later SetupEach groups on the same collection tell a failed element from a failed collection.
        /// </summary>
        internal int ElementIndex { get; private set; } = -1;

        /// <summary>
        /// Returns a copy of this error marked as being about one element of a collection.
        /// </summary>
        internal ValidationError ForElement(int index)
        {
            var result = (ValidationError)MemberwiseClone();
            result.ElementIndex = index;
            return result;
        }

        /// <summary>
        /// Returns a copy of this error with a different <see cref="PropertyPath"/>.
        /// </summary>
        internal ValidationError WithPropertyPath(string propertyPath)
        {
            var result = (ValidationError)MemberwiseClone();
            result._propertyPath = propertyPath ?? string.Empty;
            return result;
        }

        public override string ToString()
        {
            return string.Format("{0}: {1} ({2})", string.IsNullOrEmpty(_propertyPath) ? "<object>" : _propertyPath, _errorCode, _severity);
        }
    }
}
