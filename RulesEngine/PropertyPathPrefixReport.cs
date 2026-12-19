using System;
using System.Linq.Expressions;

namespace SpearSoft.RulesEngine
{
    /// <summary>
    /// Passes everything through to the wrapped report, but prefixes <see cref="ValidationError.PropertyPath"/>
    /// on added errors. Composition invokers use it so errors on nested objects get paths like <c>Customer.Name</c>
    /// or <c>Lines[2].Quantity</c> relative to the root object.
    /// </summary>
    internal sealed class PropertyPathPrefixReport : IValidationReport
    {
        private readonly IValidationReport _inner;
        private readonly string _prefix;

        private PropertyPathPrefixReport(IValidationReport inner, string prefix)
        {
            _inner = inner;
            _prefix = prefix;
        }

        public static IValidationReport Wrap(IValidationReport report, string prefix)
        {
            if (report == null) throw new ArgumentNullException("report");
            if (string.IsNullOrEmpty(prefix)) return report;

            //Flatten nested prefixes rather than stacking wrappers.
            var prefixed = report as PropertyPathPrefixReport;
            if (prefixed != null) return new PropertyPathPrefixReport(prefixed._inner, PropertyPaths.Combine(prefixed._prefix, prefix));
            return new PropertyPathPrefixReport(report, prefix);
        }

        public void AddError(ValidationError validationError)
        {
            if (validationError == null) throw new ArgumentNullException("validationError");
            _inner.AddError(validationError.WithPropertyPath(PropertyPaths.Combine(_prefix, validationError.PropertyPath)));
        }

        public bool HasError<T, R>(T value, Expression<Func<T, R>> expression, out ValidationError[] validationErrors)
        {
            return _inner.HasError(value, expression, out validationErrors);
        }

        public bool HasError(object value, EquatableExpression expression)
        {
            return _inner.HasError(value, expression);
        }

        public string GetErrorMessage<T, R>(T value, Expression<Func<T, R>> expression, IErrorResolver resolver)
        {
            return _inner.GetErrorMessage(value, expression, resolver);
        }

        public bool HasErrors
        {
            get { return _inner.HasErrors; }
        }
    }
}
