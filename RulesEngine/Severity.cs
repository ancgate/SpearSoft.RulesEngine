namespace SpearSoft.RulesEngine
{
    /// <summary>
    /// How serious a failed rule is. Set it with <c>.WithSeverity(...)</c> after a rule.
    /// </summary>
    /// <remarks>
    /// Only <see cref="Error"/> makes a report invalid. <see cref="Warning"/> and <see cref="Info"/> failures are
    /// recorded on the report (see <see cref="ValidationReport.Errors"/>) but don't set
    /// <see cref="IValidationReport.HasErrors"/>, don't short-circuit validation, and don't stop later rules on the same field.
    /// </remarks>
    public enum Severity
    {
        Error = 0,
        Warning = 1,
        Info = 2
    }
}
