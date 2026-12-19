using System;
using System.Linq.Expressions;
using System.Text.RegularExpressions;
using SpearSoft.RulesEngine.Rules;

namespace SpearSoft.RulesEngine
{
    /// <summary>
    /// Replaces the named tokens {PropertyName} and {OtherPropertyName} in message templates before string.Format
    /// fills in {0}, {1}, ... An escaped token ({{PropertyName}}) is left alone, so it prints literally.
    /// </summary>
    internal static class MessageTokens
    {
        public const string PropertyNameToken = "{PropertyName}";
        public const string OtherPropertyNameToken = "{OtherPropertyName}";

        private static readonly Regex PropertyNamePattern = new Regex(@"(?<!\{)\{PropertyName\}(?!\})", RegexOptions.Compiled);
        private static readonly Regex OtherPropertyNamePattern = new Regex(@"(?<!\{)\{OtherPropertyName\}(?!\})", RegexOptions.Compiled);

        public static string Replace(string format, string propertyName, string otherPropertyName)
        {
            if (format == null) return null;
            if (format.IndexOf(PropertyNameToken, StringComparison.Ordinal) >= 0)
                format = PropertyNamePattern.Replace(format, ForFormat(propertyName));
            if (format.IndexOf(OtherPropertyNameToken, StringComparison.Ordinal) >= 0)
                format = OtherPropertyNamePattern.Replace(format, ForFormat(otherPropertyName));
            return format;
        }

        /// <summary>
        /// The other side of a cross-field rule, e.g. "ConfirmPassword". Null when the rule isn't cross-field;
        /// empty when the other side isn't a property (e.g. a constant).
        /// </summary>
        public static string OtherPropertyName(IRule rule)
        {
            var crossField = rule as ICrossFieldRule;
            if (crossField == null || crossField.OtherExpression == null) return null;
            return DisplayPath(crossField.OtherExpression);
        }

        /// <summary>
        /// True when a cross-field rule compares with a computed value of the object that has no property name,
        /// e.g. <c>MustEqual(a => a.ConfirmPassword ?? "")</c>. Its value must not be printed either.
        /// </summary>
        public static bool ComparesWithUnnamedValue(IRule rule)
        {
            var crossField = rule as ICrossFieldRule;
            return crossField != null && IsUnnamedValueOfObject(crossField.OtherExpression);
        }

        /// <summary>
        /// The property path of a bound or other side, e.g. "ConfirmPassword" or "Customer.Name". Empty when it isn't a property.
        /// </summary>
        public static string DisplayPath(LambdaExpression expression)
        {
            if (expression == null) return string.Empty;
            var path = PropertyPaths.FromExpression(expression);

            //After SetupEach, cross-field rules see an ElementContext: x => x.Parent.MaxQuantity means "MaxQuantity".
            var parameterType = expression.Parameters[0].Type;
            if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition() == typeof(ElementContext<,>)
                && path.StartsWith("Parent.", StringComparison.Ordinal))
            {
                path = path.Substring("Parent.".Length);
            }
            return path;
        }

        /// <summary>
        /// True for an expression that reads the object (so isn't a constant) but has no property path,
        /// e.g. <c>a => a.ConfirmPassword ?? ""</c> or <c>a => a.Min + 1</c>.
        /// </summary>
        public static bool IsUnnamedValueOfObject(LambdaExpression expression)
        {
            if (expression == null || expression.Parameters.Count != 1) return false;
            if (!string.IsNullOrEmpty(DisplayPath(expression))) return false;
            var finder = new ParameterFinder(expression.Parameters[0]);
            finder.Visit(expression.Body);
            return finder.Found;
        }

        private sealed class ParameterFinder : ExpressionVisitor
        {
            private readonly ParameterExpression _parameter;

            public ParameterFinder(ParameterExpression parameter)
            {
                _parameter = parameter;
            }

            public bool Found { get; private set; }

            protected override Expression VisitParameter(ParameterExpression node)
            {
                if (node == _parameter) Found = true;
                return node;
            }
        }

        /// <summary>
        /// Name used for {PropertyName} when a rule is on the object itself: the type name without generic arity.
        /// </summary>
        public static string DisplayName(Type type)
        {
            if (type == null) return string.Empty;
            var name = type.Name;
            var tick = name.IndexOf('`');
            return tick < 0 ? name : name.Substring(0, tick);
        }

        private static string ForFormat(string value)
        {
            //Escape for string.Format (braces) and for Regex.Replace ($).
            return (value ?? string.Empty).Replace("{", "{{").Replace("}", "}}").Replace("$", "$$");
        }
    }
}
