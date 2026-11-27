using System;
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

            var path = PropertyPaths.FromExpression(crossField.OtherExpression);

            //After SetupEach, cross-field rules see an ElementContext: x => x.Parent.MaxQuantity means "MaxQuantity".
            var parameterType = crossField.OtherExpression.Parameters[0].Type;
            if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition() == typeof(ElementContext<,>)
                && path.StartsWith("Parent.", StringComparison.Ordinal))
            {
                path = path.Substring("Parent.".Length);
            }
            return path;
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
