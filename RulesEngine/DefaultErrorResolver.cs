using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Linq.Expressions;
using System.Reflection;

namespace SpearSoft.RulesEngine
{
    public class DefaultErrorResolver : IErrorResolver, IValidationErrorMessageResolver
    {
        private readonly List<MessageEntry> _messageEntries = new List<MessageEntry>();
        private DefaultMessages _defaultMessages;

        /// <summary>
        /// Creates a resolver that falls back to the built-in default messages.
        /// </summary>
        public DefaultErrorResolver()
            : this(new DefaultMessages())
        {
        }

        /// <param name="defaultMessages">Templates for failed rules that have no configured message. Null turns default messages off.</param>
        public DefaultErrorResolver(DefaultMessages defaultMessages)
        {
            _defaultMessages = defaultMessages;
        }

        /// <summary>
        /// Gets or sets the templates used for failed rules that have no configured message. Null turns default messages off
        /// (GetErrorMessage then returns null for those rules).
        /// </summary>
        public DefaultMessages DefaultMessages
        {
            get { return _defaultMessages; }
            set { _defaultMessages = value; }
        }

        private EquatableExpression GetSelf(Type type)
        {
            var p = Expression.Parameter(type, "p");
            var lambda = Expression.Lambda(p, p);
            return new EquatableExpression(lambda);
        }

        public void AddEntry(MessageEntry entry)
        {
            if (entry == null) throw new System.ArgumentNullException("entry");

            //If the expression returns self, ignore the expression.
            var expression = entry.Expression == GetSelf(entry.Expression.ParameterType) ? null : entry.Expression;

            //It is possible that AddEntry is called multiple times with the same MessageEntry. It is has no other consequence other than bloating _messageEntries.
            //Still, prevent that from happening.
            if (_messageEntries.Any(m => m.Type == entry.Type && m.Expression == expression && m.Rule == entry.Rule && m.Message == entry.Message)) return;
            _messageEntries.Add(new MessageEntry(entry.Type, expression, entry.Rule, entry.Message));
        }


        public string GetErrorMessage(Type type, EquatableExpression expression, IRule rule, object[] arguments)
        {
            var propertyPath = expression == null ? string.Empty : PropertyPaths.FromExpression(expression.Expression);
            return GetErrorMessage(type, expression, rule, arguments, propertyPath);
        }

        /// <summary>
        /// Gets the message for a failure, using its <see cref="ValidationError.PropertyPath"/> for {PropertyName}.
        /// </summary>
        public string GetErrorMessage(ValidationError validationError)
        {
            if (validationError == null) throw new ArgumentNullException("validationError");

            //Messages are registered against the type and expression the rule was set up on.
            var hasOrigin = validationError.OriginatingValue != null;
            var type = hasOrigin ? validationError.OriginatingValue.GetType() : validationError.Value.GetType();
            var expression = hasOrigin ? validationError.OriginatingExpression : validationError.Expression;
            return GetErrorMessage(type, expression, validationError.Rule, validationError.ValidationArguments, validationError.PropertyPath);
        }

        private string GetErrorMessage(Type type, EquatableExpression expression, IRule rule, object[] arguments, string propertyPath)
        {
            var entry = GetEntry(type, rule, expression);
            if (entry == null)
            {
                foreach (Type baseType in GetTypeHierarchy(type))
                {
                    entry = GetEntry(baseType, rule, expression);
                    if (entry != null) break;
                }
            }

            //A configured message (rule, property or class level) always wins. Otherwise use the rule's default.
            //NOTE: no default when rule is null: callers use that to ask "is a message configured?" (see ValidationReport).
            string format;
            if (entry != null) format = entry.Message();
            else if (rule != null && _defaultMessages != null) format = _defaultMessages.GetTemplate(rule, arguments);
            else return null;
            if (format == null) return null;

            var propertyName = string.IsNullOrEmpty(propertyPath) ? MessageTokens.DisplayName(type) : propertyPath;
            return FormatMessage(format, arguments ?? new object[0], rule, propertyName);
        }

        /// <summary>
        /// Fills in {PropertyName} and {OtherPropertyName}, then the positional arguments.
        /// </summary>
        protected virtual string FormatMessage(string format, object[] arguments, IRule rule, string propertyName)
        {
            return FormatMessage(MessageTokens.Replace(format, propertyName, MessageTokens.OtherPropertyName(rule)), arguments);
        }

        protected virtual string FormatMessage(string format, object[] arguments)
        {
            var paddedArgs = new object[15];
            arguments.CopyTo(paddedArgs, 0);
            return string.Format(format, paddedArgs);
        }

        protected virtual MessageEntry GetEntry(Type type, IRule rule, EquatableExpression expression)
        {
            var entries = _messageEntries.ToArray();
            //entries = entries.Where(e => e.Type.IsAssignableFrom(validationError.Value.GetType())).ToArray();
            entries = entries.Where(e => e.Type == type).ToArray();
            if (entries.Length == 0) return null;

            var entriesByExpression = entries.Where(e => expression == null || expression.AppliesTo(e.Expression)).ToArray();
            if (entriesByExpression.Length == 0)
            {
                entriesByExpression = entries.Where(e => e.Expression == null).ToArray();
                if (entriesByExpression.Length == 0) return null;
            }

            var entriesByRule = entriesByExpression.Where(e => object.ReferenceEquals(e.Rule, rule)).ToArray();
            if (entriesByRule.Length == 0)
            {
                entriesByRule = entriesByExpression.Where(e => object.ReferenceEquals(e.Rule, null)).ToArray();
                if (entriesByRule.Length == 0) return null;
            }
            return entriesByRule.Last();
        }

        private Type[] GetTypeHierarchy(Type type)
        {
            List<Type> result = new List<Type>();
            var t = type.BaseType;
            while (t != typeof(object) && t != null)
            {
                result.Add(t);
                t = t.BaseType;
            }
            result.AddRange(GetInterfaces(type));
            return result.ToArray();
        }

        private Type[] GetInterfaces(Type type)
        {
            if (type.BaseType != null && type.BaseType != typeof(object))
            {
                return type.GetInterfaces().Except(GetInterfaces(type.BaseType)).ToArray();
            }
            return type.GetInterfaces();
        }

        public DefaultErrorResolver Clone()
        {
            var result = new DefaultErrorResolver(_defaultMessages);
            result._messageEntries.AddRange(_messageEntries);
            return result;
        }

        object ICloneable.Clone()
        {
            return Clone();
        }
    }
}
