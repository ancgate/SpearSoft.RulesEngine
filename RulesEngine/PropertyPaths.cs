using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq.Expressions;
using System.Text;

namespace SpearSoft.RulesEngine
{
    /// <summary>
    /// Builds property paths such as <c>Customer.Name</c> or <c>Lines[2].Quantity</c> from lambda expressions.
    /// </summary>
    internal static class PropertyPaths
    {
        /// <summary>
        /// Returns the member path of a single-parameter lambda, e.g. <c>o => o.Customer.Name</c> gives <c>Customer.Name</c>.
        /// Returns an empty string for <c>o => o</c> and for expressions that aren't a member chain rooted at the parameter.
        /// </summary>
        public static string FromExpression(LambdaExpression expression)
        {
            if (expression == null || expression.Parameters.Count != 1) return string.Empty;

            var parameter = expression.Parameters[0];
            var segments = new List<string>(); // collected outermost first
            var node = expression.Body;

            while (node != parameter)
            {
                if (node == null) return string.Empty;

                switch (node.NodeType)
                {
                    case ExpressionType.MemberAccess:
                        var member = (MemberExpression)node;
                        segments.Add(member.Member.Name);
                        node = member.Expression;
                        break;

                    case ExpressionType.Convert:
                    case ExpressionType.ConvertChecked:
                    case ExpressionType.TypeAs:
                    case ExpressionType.Quote:
                        node = ((UnaryExpression)node).Operand;
                        break;

                    case ExpressionType.ArrayLength:
                        segments.Add("Length");
                        node = ((UnaryExpression)node).Operand;
                        break;

                    case ExpressionType.ArrayIndex:
                        var arrayIndex = (BinaryExpression)node;
                        segments.Add("[" + FormatIndex(arrayIndex.Right) + "]");
                        node = arrayIndex.Left;
                        break;

                    case ExpressionType.Call:
                        var call = (MethodCallExpression)node;
                        if (call.Object != null && call.Method.Name == "get_Item" && call.Arguments.Count == 1)
                        {
                            //Indexer, e.g. o => o.Lines[2]
                            segments.Add("[" + FormatIndex(call.Arguments[0]) + "]");
                            node = call.Object;
                        }
                        else if (call.Object != null)
                        {
                            //Instance method, e.g. o => o.Name.Trim(): the path is the object's.
                            node = call.Object;
                        }
                        else if (call.Arguments.Count > 0)
                        {
                            //Static or extension method, e.g. o => o.Lines.Count(): the path is the first argument's.
                            node = call.Arguments[0];
                        }
                        else
                        {
                            return string.Empty;
                        }
                        break;

                    default:
                        return string.Empty;
                }
            }

            var result = new StringBuilder();
            for (int i = segments.Count - 1; i >= 0; i--)
            {
                result = Append(result, segments[i]);
            }
            return result.ToString();
        }

        /// <summary>
        /// Joins two paths: <c>Combine("Customer", "Name")</c> gives <c>Customer.Name</c>, <c>Combine("Lines", "[2]")</c> gives <c>Lines[2]</c>.
        /// </summary>
        public static string Combine(string prefix, string path)
        {
            if (string.IsNullOrEmpty(prefix)) return path ?? string.Empty;
            if (string.IsNullOrEmpty(path)) return prefix;
            return Append(new StringBuilder(prefix), path).ToString();
        }

        /// <summary>
        /// Appends an element index: <c>Index("Lines", 2)</c> gives <c>Lines[2]</c>.
        /// </summary>
        public static string Index(string path, int index)
        {
            return (path ?? string.Empty) + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
        }

        private static StringBuilder Append(StringBuilder builder, string segment)
        {
            if (builder.Length > 0 && segment[0] != '[') builder.Append('.');
            return builder.Append(segment);
        }

        private static string FormatIndex(Expression index)
        {
            var constant = index as ConstantExpression;
            if (constant == null || constant.Value == null) return "?";
            return Convert.ToString(constant.Value, CultureInfo.InvariantCulture);
        }
    }
}
