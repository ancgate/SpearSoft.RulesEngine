namespace SpearSoft.RulesEngine
{
    /// <summary>
    /// Optional for an <see cref="IErrorResolver"/>: builds the message from the whole <see cref="ValidationError"/>,
    /// so it can use <see cref="ValidationError.PropertyPath"/> (e.g. <c>Lines[2].Quantity</c>), which the
    /// type/expression lookup can't see. <see cref="ValidationReport"/> uses it when the resolver implements it.
    /// </summary>
    public interface IValidationErrorMessageResolver
    {
        string GetErrorMessage(ValidationError validationError);
    }
}
