using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using SpearSoft.RulesEngine.Rules;

namespace SpearSoft.RulesEngine
{
    /// <summary>
    /// Message templates used when a failed rule has no <c>WithMessage</c> (and no property- or class-level message applies).
    /// One template per <see cref="IRule.RuleKind"/>; rules without one use <see cref="Fallback"/>.
    /// </summary>
    /// <remarks>
    /// Templates use the rule's validation arguments as <c>{0}</c>, <c>{1}</c>, ... plus two tokens:
    /// <c>{PropertyName}</c> (the property path, e.g. <c>Customer.Name</c> or <c>Tags[3]</c>; the type name for
    /// rules on the object itself) and <c>{OtherPropertyName}</c> (the property a cross-field rule compares with).
    /// The tokens also work in your own <c>WithMessage</c> texts.
    /// <para>
    /// Change a template with the indexer, e.g. <c>builder.DefaultMessages[RuleKinds.NotNullRule] = "{PropertyName} is required"</c>,
    /// or subclass and override <see cref="GetTemplate"/> (e.g. to read localized resources). Configure before validating:
    /// the class isn't safe to change while other threads validate.
    /// </para>
    /// </remarks>
    public class DefaultMessages
    {
        private const string BetweenBothInclusive = "'{PropertyName}' must be between {0} and {1}.";
        private const string CountBetween = "'{PropertyName}' must have between {0} and {1} item(s), but has {2}.";
        private const string BuiltInFallback = "'{PropertyName}' is not valid.";

        private static readonly Dictionary<string, string> BuiltIn = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { RuleKinds.BetweenRule, BetweenBothInclusive },
            { RuleKinds.ContainsRule, "'{PropertyName}' must contain '{0}'." },
            { RuleKinds.CountRule, CountBetween },
            { RuleKinds.EqualRule, "'{PropertyName}' must be equal to '{0}'." },
            { RuleKinds.GenericRule, "'{PropertyName}' is not valid." },
            { RuleKinds.GreaterThanRule, "'{PropertyName}' must be greater than {0}." },
            { RuleKinds.GreaterThanOrEqualToRule, "'{PropertyName}' must be greater than or equal to {0}." },
            { RuleKinds.LessThanRule, "'{PropertyName}' must be less than {0}." },
            { RuleKinds.LessThanOrEqualToRule, "'{PropertyName}' must be less than or equal to {0}." },
            { RuleKinds.NoLeadingWhitespaceRule, "'{PropertyName}' must not start with whitespace." },
            { RuleKinds.NotEmptyRule, "'{PropertyName}' must not be empty." },
            { RuleKinds.NotEqualRule, "'{PropertyName}' must not be equal to '{0}'." },
            { RuleKinds.NotNullOrEmpty, "'{PropertyName}' must not be empty." },
            { RuleKinds.NotNullRule, "'{PropertyName}' is required." },
            { RuleKinds.NotOneOfRule, "'{PropertyName}' must not be one of: {0}." },
            { RuleKinds.NullRule, "'{PropertyName}' must be empty." },
            { RuleKinds.OfTypeRule, "'{PropertyName}' must be of type {0}." },
            { RuleKinds.OneOfRule, "'{PropertyName}' must be one of: {0}." },
            { RuleKinds.RegexRule, "'{PropertyName}' is not in the correct format." },
            { RuleKinds.UniqueRule, "'{PropertyName}' must be unique: '{0}' already appears at index {1}." },
        };

        private readonly Dictionary<string, string> _templates;

        public DefaultMessages()
        {
            _templates = new Dictionary<string, string>(BuiltIn, StringComparer.Ordinal);
            Fallback = BuiltInFallback;
        }

        /// <summary>
        /// Gets or sets the template for a rule kind (see <see cref="RuleKinds"/>, or your own rule's RuleKind).
        /// Setting null removes it, so that rule kind uses <see cref="Fallback"/>.
        /// </summary>
        public string this[string ruleKind]
        {
            get
            {
                if (ruleKind == null) throw new ArgumentNullException("ruleKind");
                string template;
                return _templates.TryGetValue(ruleKind, out template) ? template : null;
            }
            set
            {
                if (ruleKind == null) throw new ArgumentNullException("ruleKind");
                if (value == null) _templates.Remove(ruleKind);
                else _templates[ruleKind] = value;
            }
        }

        /// <summary>
        /// Gets or sets the template for rule kinds that have none (e.g. custom rules). Null means no message for them.
        /// </summary>
        public string Fallback { get; set; }

        /// <summary>
        /// Returns the template for a failed rule, or null for no message.
        /// </summary>
        /// <remarks>
        /// While a built-in template hasn't been changed, it is refined from the arguments: cross-field comparisons name
        /// the other property instead of printing its value (so <c>MustEqual(o => o.ConfirmPassword)</c> never echoes a
        /// password), MustBeBetween describes exclusive bounds, count rules say "at least"/"at most", and MustBeOneOf on an
        /// IQueryable names the rejected value instead of the query (MustNotBeOneOf doesn't echo it). A template you set is used as-is.
        /// </remarks>
        public virtual string GetTemplate(IRule rule, object[] arguments)
        {
            if (rule == null || rule.RuleKind == null) return Fallback;

            string template;
            if (!_templates.TryGetValue(rule.RuleKind, out template)) return Fallback;

            string builtIn;
            if (BuiltIn.TryGetValue(rule.RuleKind, out builtIn) && template == builtIn)
            {
                return Refine(rule, arguments ?? new object[0], template);
            }
            return template;
        }

        private static string Refine(IRule rule, object[] arguments, string template)
        {
            var namesOtherProperty = !string.IsNullOrEmpty(MessageTokens.OtherPropertyName(rule));
            //Compared with a computed value of the object (e.g. a => a.ConfirmPassword ?? ""): don't print it either.
            var unnamedOther = !namesOtherProperty && MessageTokens.ComparesWithUnnamedValue(rule);

            switch (rule.RuleKind)
            {
                case RuleKinds.LessThanRule:
                    if (namesOtherProperty) return "'{PropertyName}' must be less than '{OtherPropertyName}'.";
                    return unnamedOther ? "'{PropertyName}' must be less than the value it is compared with." : template;
                case RuleKinds.LessThanOrEqualToRule:
                    if (namesOtherProperty) return "'{PropertyName}' must be less than or equal to '{OtherPropertyName}'.";
                    return unnamedOther ? "'{PropertyName}' must be less than or equal to the value it is compared with." : template;
                case RuleKinds.GreaterThanRule:
                    if (namesOtherProperty) return "'{PropertyName}' must be greater than '{OtherPropertyName}'.";
                    return unnamedOther ? "'{PropertyName}' must be greater than the value it is compared with." : template;
                case RuleKinds.GreaterThanOrEqualToRule:
                    if (namesOtherProperty) return "'{PropertyName}' must be greater than or equal to '{OtherPropertyName}'.";
                    return unnamedOther ? "'{PropertyName}' must be greater than or equal to the value it is compared with." : template;
                case RuleKinds.EqualRule:
                    if (namesOtherProperty) return "'{PropertyName}' must be equal to '{OtherPropertyName}'.";
                    return unnamedOther ? "'{PropertyName}' must be equal to the value it is compared with." : template;
                case RuleKinds.NotEqualRule:
                    if (namesOtherProperty) return "'{PropertyName}' must not be equal to '{OtherPropertyName}'.";
                    return unnamedOther ? "'{PropertyName}' must not be equal to the value it is compared with." : template;

                case RuleKinds.BetweenRule:
                    return RefineBetween(rule, arguments);

                case RuleKinds.CountRule:
                    if (arguments.Length > 1)
                    {
                        var min = arguments[0] is int ? (int)arguments[0] : 0;
                        var max = arguments[1] as int?;
                        if (!max.HasValue) return "'{PropertyName}' must have at least {0} item(s), but has {2}.";
                        if (min == 0) return "'{PropertyName}' must have at most {1} item(s), but has {2}.";
                        if (min == max.Value) return "'{PropertyName}' must have exactly {0} item(s), but has {2}.";
                    }
                    return template;

                case RuleKinds.OneOfRule:
                    //{0} of an IQueryable is the query itself (printing it would be meaningless, enumerating it would hit the database).
                    return IsQueryable(arguments) ? "'{1}' is not an allowed value for '{PropertyName}'." : template;
                case RuleKinds.NotOneOfRule:
                    //Deny lists (banned passwords, words, ...) shouldn't echo the rejected value.
                    return IsQueryable(arguments) ? "'{PropertyName}' has a value that is not allowed." : template;
            }
            return template;
        }

        /// <summary>
        /// Describes the bounds: a property bound by name (MustBeBetween(o => o.MinDate, o => o.MaxDate) says 'MinDate'),
        /// a literal bound by value ({0}, {1}), a computed bound of the object without its value.
        /// </summary>
        private static string RefineBetween(IRule rule, object[] arguments)
        {
            var bounds = arguments.Length > 3 && arguments[3] is BetweenRuleBoundsOption
                ? (BetweenRuleBoundsOption)arguments[3]
                : BetweenRuleBoundsOption.BothInclusive;

            var range = rule as IRangeRule;
            var lower = range == null ? "{0}" : DescribeBound(range.LowerExpression, "{0}", "the lower bound");
            var upper = range == null ? "{1}" : DescribeBound(range.UpperExpression, "{1}", "the upper bound");

            switch (bounds)
            {
                case BetweenRuleBoundsOption.BothExclusive:
                    return "'{PropertyName}' must be greater than " + lower + " and less than " + upper + ".";
                case BetweenRuleBoundsOption.LowerInclusiveUpperExclusive:
                    return "'{PropertyName}' must be at least " + lower + " and less than " + upper + ".";
                case BetweenRuleBoundsOption.LowerExclusiveUpperInclusive:
                    return "'{PropertyName}' must be greater than " + lower + " and at most " + upper + ".";
                default:
                    return "'{PropertyName}' must be between " + lower + " and " + upper + ".";
            }
        }

        private static string DescribeBound(LambdaExpression bound, string valuePlaceholder, string unnamed)
        {
            var path = MessageTokens.DisplayPath(bound);
            //Escape braces: the template still goes through string.Format.
            if (!string.IsNullOrEmpty(path)) return "'" + path.Replace("{", "{{").Replace("}", "}}") + "'";
            return MessageTokens.IsUnnamedValueOfObject(bound) ? unnamed : valuePlaceholder;
        }

        private static bool IsQueryable(object[] arguments)
        {
            return arguments.Length > 0 && arguments[0] is IQueryable;
        }
    }
}
