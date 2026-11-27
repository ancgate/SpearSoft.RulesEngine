namespace SpearSoft.RulesEngine.Fluent
{
    /// <summary>
    /// Per-rule settings written by <c>WithSeverity</c> / <c>WithErrorCode</c> and read when the rule is registered.
    /// </summary>
    /// <remarks>
    /// One instance is created for each MustXxx rule and stored on the rule's scope. It is deliberately NOT an
    /// <see cref="IFluentScopeValue"/>, so child scopes (e.g. the one <c>WithMessage</c> creates) share the same
    /// instance and a <c>.WithMessage(...).WithSeverity(...)</c> chain still updates the rule it follows.
    /// Build() runs after the whole chain has been written, so the registered rule sees the final values.
    /// </remarks>
    internal sealed class RuleOptions
    {
        public Severity Severity = Severity.Error;

        /// <summary>
        /// Null means "use the rule's RuleKind".
        /// </summary>
        public string ErrorCode;
    }
}
