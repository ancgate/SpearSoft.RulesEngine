using System.Linq.Expressions;

namespace SpearSoft.RulesEngine.Rules
{
    /// <summary>
    /// Implemented by rules that compare a property with another expression on the same object,
    /// e.g. <c>MustEqual(o => o.ConfirmPassword)</c>. Default messages use it to name the other property
    /// (<c>{OtherPropertyName}</c>) instead of printing its value.
    /// </summary>
    public interface ICrossFieldRule
    {
        /// <summary>
        /// Gets the expression the property is compared with, e.g. <c>o => o.ConfirmPassword</c>.
        /// </summary>
        LambdaExpression OtherExpression { get; }
    }

    /// <summary>
    /// Implemented by MustBeBetween rules, so default messages can name bounds that are properties
    /// (<c>MustBeBetween(o => o.MinDate, o => o.MaxDate)</c>) instead of printing their values.
    /// </summary>
    internal interface IRangeRule
    {
        LambdaExpression LowerExpression { get; }
        LambdaExpression UpperExpression { get; }
    }
}
