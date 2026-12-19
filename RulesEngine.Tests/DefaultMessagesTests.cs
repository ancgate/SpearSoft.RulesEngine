using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SpearSoft.RulesEngine.Fluent;
using SpearSoft.RulesEngine.Rules;

namespace SpearSoft.RulesEngine.Tests
{
    [TestFixture]
    public class DefaultMessagesTests
    {
        private class Sample
        {
            public string Required { get; set; }
            public string Empty { get; set; }
            public string Text { get; set; }
            public int Less { get; set; }
            public int LessOrEqual { get; set; }
            public int Greater { get; set; }
            public int GreaterOrEqual { get; set; }
            public int Between { get; set; }
            public string Equal { get; set; }
            public string NotEqual { get; set; }
            public string OneOf { get; set; }
            public string NotOneOf { get; set; }
            public string Pattern { get; set; }
            public object Typed { get; set; }
            public string Trimmed { get; set; }
            public int Generic { get; set; }
            public List<string> Items { get; set; }
            public List<string> Counted { get; set; }
            public List<string> Containing { get; set; }
            public List<string> Unique { get; set; }
        }

        private class Account
        {
            public string Password { get; set; }
            public string ConfirmPassword { get; set; }
            public DateTime Start { get; set; }
            public DateTime End { get; set; }
            public DateTime Earliest { get; set; }
            public DateTime Latest { get; set; }
            public int Max { get; set; }
            public int[] Scores { get; set; }
            public string Status { get; set; }
            public List<string> Tags { get; set; }
        }

        private class Customer
        {
            public string Name { get; set; }
        }

        private class Line
        {
            public int Quantity { get; set; }
        }

        private class Order
        {
            public int Number { get; set; }
            public Customer Customer { get; set; }
            public List<Line> Lines { get; set; }
        }

        private class CustomRule : IRule<int>
        {
            public ValidationResult Validate(int value)
            {
                return ValidationResult.Fail();
            }

            public string RuleKind
            {
                get { return "CustomRule"; }
            }
        }

        private class FrenchMessages : DefaultMessages
        {
            public override string GetTemplate(IRule rule, object[] arguments)
            {
                if (rule.RuleKind == RuleKinds.NotNullRule) return "'{PropertyName}' est obligatoire.";
                return base.GetTemplate(rule, arguments);
            }
        }

        private static string[] Messages(IEngine engine, object value)
        {
            var report = new ValidationReport(engine);
            report.Validate(value);
            return report.Errors.Select(e => report.GetErrorMessage(e)).ToArray();
        }

        [Test]
        public void EveryRuleKindHasABuiltInTemplate()
        {
            var defaults = new DefaultMessages();
            var kinds = typeof(RuleKinds).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (string)f.GetValue(null));
            foreach (var kind in kinds)
            {
                Assert.IsNotNull(defaults[kind], "No default message for " + kind);
            }
        }

        [Test]
        public void EveryBuiltInRuleGetsAReadableMessage()
        {
            var builder = new FluentBuilder();
            builder.For<Sample>()
                .Setup(s => s.Required).MustNotBeNull()
                .Setup(s => s.Empty).MustBeNull()
                .Setup(s => s.Text).MustNotBeNullOrEmpty()
                .Setup(s => s.Less).MustBeLessThan(10)
                .Setup(s => s.LessOrEqual).MustBeLessThanOrEqualTo(10)
                .Setup(s => s.Greater).MustBeGreaterThan(0)
                .Setup(s => s.GreaterOrEqual).MustBeGreaterThanOrEqualTo(1)
                .Setup(s => s.Between).MustBeBetween(1, 10)
                .Setup(s => s.Equal).MustEqual("yes")
                .Setup(s => s.NotEqual).MustNotEqual("no")
                .Setup(s => s.OneOf).MustBeOneOf("a", "b")
                .Setup(s => s.NotOneOf).MustNotBeOneOf("x", "y")
                .Setup(s => s.Pattern).MustMatchRegex(@"^\d+$")
                .Setup(s => s.Typed).MustBeOfType(typeof(int))
                .Setup(s => s.Trimmed).MustPassRule(new NoLeadingWhitespaceRule())
                .Setup(s => s.Generic).MustPassGenericRule(v => v > 0)
                .Setup(s => s.Items).MustNotBeEmpty()
                .Setup(s => s.Counted).MustHaveCountBetween(2, 3)
                .Setup(s => s.Containing).MustContain("main")
                .SetupEach(s => s.Unique).MustBeUnique();

            var sample = new Sample
            {
                Empty = "x", Text = "", Less = 10, LessOrEqual = 11, Greater = 0, GreaterOrEqual = 0, Between = 11,
                Equal = "no", NotEqual = "no", OneOf = "c", NotOneOf = "x", Pattern = "abc", Typed = "text", Trimmed = " x",
                Generic = 0, Items = new List<string>(), Counted = new List<string> { "1" }, Containing = new List<string> { "other" },
                Unique = new List<string> { "a", "a" },
            };

            CollectionAssert.AreEqual(new[]
            {
                "'Required' is required.",
                "'Empty' must be empty.",
                "'Text' must not be empty.",
                "'Less' must be less than 10.",
                "'LessOrEqual' must be less than or equal to 10.",
                "'Greater' must be greater than 0.",
                "'GreaterOrEqual' must be greater than or equal to 1.",
                "'Between' must be between 1 and 10.",
                "'Equal' must be equal to 'yes'.",
                "'NotEqual' must not be equal to 'no'.",
                "'OneOf' must be one of: a, b.",
                "'NotOneOf' must not be one of: x, y.",
                "'Pattern' is not in the correct format.",
                "'Typed' must be of type System.Int32.",
                "'Trimmed' must not start with whitespace.",
                "'Generic' is not valid.",
                "'Items' must not be empty.",
                "'Counted' must have between 2 and 3 item(s), but has 1.",
                "'Containing' must contain 'main'.",
                "'Unique[1]' must be unique: 'a' already appears at index 0.",
            }, Messages(builder.Build(), sample));
        }

        [Test]
        public void BuiltInTemplatesAdaptToTheRulesArguments()
        {
            var builder = new FluentBuilder();
            builder.For<Sample>()
                .Setup(s => s.Less).MustBeBetween(1, 10, BetweenRuleBoundsOption.BothExclusive)
                .Setup(s => s.LessOrEqual).MustBeBetween(1, 10, BetweenRuleBoundsOption.LowerInclusiveUpperExclusive)
                .Setup(s => s.Greater).MustBeBetween(1, 10, BetweenRuleBoundsOption.LowerExclusiveUpperInclusive)
                .Setup(s => s.Items).MustHaveMinCount(2)
                .Setup(s => s.Counted).MustHaveMaxCount(1)
                .Setup(s => s.Containing).MustHaveCountBetween(2, 2);
            var sample = new Sample
            {
                Less = 10, LessOrEqual = 10, Greater = 1,
                Items = new List<string> { "1" }, Counted = new List<string> { "1", "2" }, Containing = new List<string> { "1" },
            };

            CollectionAssert.AreEqual(new[]
            {
                "'Less' must be greater than 1 and less than 10.",
                "'LessOrEqual' must be at least 1 and less than 10.",
                "'Greater' must be greater than 1 and at most 10.",
                "'Items' must have at least 2 item(s), but has 1.",
                "'Counted' must have at most 1 item(s), but has 2.",
                "'Containing' must have exactly 2 item(s), but has 1.",
            }, Messages(builder.Build(), sample));
        }

        [Test]
        public void OneOfAQueryableNamesTheRejectedValueNotTheQuery()
        {
            var builder = new FluentBuilder();
            builder.For<Account>()
                .Setup(a => a.Status).MustBeOneOf(new RecordingQueryable<string>("Open"))
                .Setup(a => a.Password).MustNotBeOneOf(new RecordingQueryable<string>("123456"));

            CollectionAssert.AreEqual(new[]
            {
                "'Bogus' is not an allowed value for 'Status'.",
                "'Password' has a value that is not allowed.",
            }, Messages(builder.Build(), new Account { Status = "Bogus", Password = "123456" }));
        }

        [Test]
        public void CrossFieldRulesNameTheOtherPropertyInsteadOfPrintingItsValue()
        {
            var builder = new FluentBuilder();
            builder.For<Account>()
                .Setup(a => a.Password).MustEqual(a => a.ConfirmPassword)
                .Setup(a => a.Start).MustBeLessThan(a => a.End)
                .SetupEach(a => a.Scores).MustBeLessThanOrEqualTo(x => x.Parent.Max);
            var account = new Account
            {
                Password = "s3cret", ConfirmPassword = "s3cr3t", Start = new DateTime(2026, 2, 1), End = new DateTime(2026, 1, 1),
                Max = 5, Scores = new[] { 1, 9 },
            };

            var messages = Messages(builder.Build(), account);

            CollectionAssert.AreEqual(new[]
            {
                "'Password' must be equal to 'ConfirmPassword'.",
                "'Start' must be less than 'End'.",
                "'Scores[1]' must be less than or equal to 'Max'.",
            }, messages);
            Assert.IsFalse(messages.Any(m => m.Contains("s3cr")), "A default message must never echo the other field's value.");
        }

        [Test]
        public void ComputedComparisonValuesAreNotPrinted()
        {
            var builder = new FluentBuilder();
            builder.For<Account>()
                .Setup(a => a.Password).MustEqual(a => a.ConfirmPassword ?? "")
                .Setup(a => a.Max).MustBeLessThan(a => a.Scores.Length + 100);
            var account = new Account { Password = "s3cret", ConfirmPassword = "s3cr3t", Max = 500, Scores = new int[0] };

            var messages = Messages(builder.Build(), account);

            CollectionAssert.AreEqual(new[]
            {
                "'Password' must be equal to the value it is compared with.",
                "'Max' must be less than the value it is compared with.",
            }, messages);
            Assert.IsFalse(messages.Any(m => m.Contains("s3cr")), "A default message must never echo the other field's value.");
        }

        [Test]
        public void CrossFieldBetweenNamesItsBounds()
        {
            var builder = new FluentBuilder();
            builder.For<Account>()
                .Setup(a => a.Start).MustBeBetween(a => a.Earliest, a => a.Latest)
                .Setup(a => a.End).MustBeBetween(a => a.Earliest, a => a.Latest, BetweenRuleBoundsOption.BothExclusive)
                .Setup(a => a.Max).MustBeBetween(1, a => a.Scores.Length);
            var account = new Account
            {
                Earliest = new DateTime(2026, 1, 1), Latest = new DateTime(2026, 1, 31),
                Start = new DateTime(2025, 12, 1), End = new DateTime(2026, 1, 31),
                Max = 9, Scores = new[] { 1, 2 },
            };

            CollectionAssert.AreEqual(new[]
            {
                "'Start' must be between 'Earliest' and 'Latest'.",
                "'End' must be greater than 'Earliest' and less than 'Latest'.",
                "'Max' must be between 1 and 'Scores.Length'.",
            }, Messages(builder.Build(), account));
        }

        [Test]
        public void BuildingFromABaseBuilderUsesThisBuildersDefaultMessages()
        {
            var baseBuilder = new FluentBuilder();
            baseBuilder.For<Account>().Setup(a => a.Status).MustNotBeNull();

            var silent = new FluentBuilder();
            silent.DefaultMessages = null;
            silent.For<Account>().Setup(a => a.Password).MustNotBeNull();
            CollectionAssert.AreEqual(new string[] { null, null }, Messages(silent.Build(baseBuilder), new Account()));

            var custom = new FluentBuilder();
            custom.DefaultMessages[RuleKinds.NotNullRule] = "{PropertyName} please";
            CollectionAssert.AreEqual(new[] { "Status please" }, Messages(custom.Build(baseBuilder), new Account()));
        }

        [Test]
        public void MessagesUseTheFullPropertyPath()
        {
            var builder = new FluentBuilder();
            builder.For<Customer>().Setup(c => c.Name).MustNotBeNull();
            builder.For<Line>().Setup(l => l.Quantity).MustBeGreaterThan(0);
            builder.For<Order>()
                .MustPassGenericRule(o => o.Number > 0)
                .Setup(o => o.Customer).CallValidate()
                .Setup(o => o.Lines).CallValidateForEachElement();
            var order = new Order { Customer = new Customer(), Lines = new List<Line> { new Line { Quantity = 1 }, new Line() } };

            CollectionAssert.AreEqual(new[]
            {
                "'Order' is not valid.",
                "'Customer.Name' is required.",
                "'Lines[1].Quantity' must be greater than 0.",
            }, Messages(builder.Build(), order));
        }

        [Test]
        public void ConfiguredMessagesWinOverDefaults()
        {
            var builder = new FluentBuilder();
            builder.For<Sample>()
                .Setup(s => s.Required).MustNotBeNull().WithMessage("Rule message")
                .Setup(s => s.Text).WithMessage("Property message").MustNotBeNullOrEmpty()
                .Setup(s => s.Less).MustBeLessThan(10);
            builder.For<Account>()
                .WithMessage("Class message")
                .Setup(a => a.Status).MustNotBeNull();

            CollectionAssert.AreEqual(new[] { "Rule message", "Property message", "'Less' must be less than 10." },
                Messages(builder.Build(), new Sample { Text = "", Less = 10 }));
            CollectionAssert.AreEqual(new[] { "Class message" }, Messages(builder.Build(), new Account()));
        }

        [Test]
        public void TemplatesCanBeChangedPerRuleKind()
        {
            var builder = new FluentBuilder();
            builder.DefaultMessages[RuleKinds.NotNullRule] = "{PropertyName} is needed";
            builder.DefaultMessages[RuleKinds.EqualRule] = "'{PropertyName}' doesn't match '{OtherPropertyName}'";
            builder.DefaultMessages["CustomRule"] = "'{PropertyName}' failed the custom rule";
            builder.For<Account>()
                .Setup(a => a.Status).MustNotBeNull()
                .Setup(a => a.Password).MustEqual(a => a.ConfirmPassword)
                .Setup(a => a.Max).MustPassRule(new CustomRule());

            CollectionAssert.AreEqual(new[]
            {
                "Status is needed",
                "'Password' doesn't match 'ConfirmPassword'",
                "'Max' failed the custom rule",
            }, Messages(builder.Build(), new Account { Password = "a", ConfirmPassword = "b" }));
        }

        [Test]
        public void CustomRulesUseTheFallback()
        {
            var builder = new FluentBuilder();
            builder.For<Account>().Setup(a => a.Max).MustPassRule(new CustomRule());
            var engine = builder.Build();

            CollectionAssert.AreEqual(new[] { "'Max' is not valid." }, Messages(engine, new Account()));

            builder.DefaultMessages.Fallback = null;
            CollectionAssert.AreEqual(new string[] { null }, Messages(engine, new Account()), "Engines share the builder's DefaultMessages.");
        }

        [Test]
        public void DefaultMessagesCanBeTurnedOff()
        {
            var builder = new FluentBuilder();
            builder.DefaultMessages = null;
            builder.For<Account>().Setup(a => a.Status).MustNotBeNull();
            var account = new Account();
            var report = new ValidationReport(builder.Build());

            report.Validate(account);

            Assert.IsTrue(report.HasErrors);
            Assert.IsNull(report.GetErrorMessage(account, a => a.Status));
            CollectionAssert.IsEmpty(report.GetErrorMessages());
        }

        [Test]
        public void TemplatesCanBeLocalizedBySubclassing()
        {
            var builder = new FluentBuilder();
            builder.DefaultMessages = new FrenchMessages();
            builder.For<Account>()
                .Setup(a => a.Status).MustNotBeNull()
                .Setup(a => a.Max).MustBeGreaterThan(0);

            CollectionAssert.AreEqual(new[] { "'Status' est obligatoire.", "'Max' must be greater than 0." },
                Messages(builder.Build(), new Account()));
        }

        [Test]
        public void PropertyNameTokenWorksInWithMessage()
        {
            var builder = new FluentBuilder();
            builder.For<Account>()
                .Setup(a => a.Max).MustBeGreaterThan(0).WithMessage("{PropertyName} must be above {0}")
                .Setup(a => a.Status).MustNotBeNull().WithMessage("Use {{PropertyName}} for the name");

            CollectionAssert.AreEqual(new[] { "Max must be above 0", "Use {PropertyName} for the name" },
                Messages(builder.Build(), new Account()));
        }

        [Test]
        public void GetErrorMessagesReturnsAMessageForEveryError()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .Setup(o => o.Number).MustBeGreaterThan(0)
                .Setup(o => o.Customer.Name).MustNotBeNull().WithMessage("Customer name is required");
            var report = new ValidationReport(builder.Build());

            report.Validate(new Order { Customer = new Customer() });

            //The nested-path message used to be dropped here: it was looked up on Customer instead of Order.
            CollectionAssert.AreEquivalent(new[] { "'Number' must be greater than 0.", "Customer name is required" }, report.GetErrorMessages());
        }

        [Test]
        public void ResolverGivesDefaultsThroughTheTypeAndExpressionLookupToo()
        {
            var resolver = new DefaultErrorResolver();
            var expression = new EquatableExpression((System.Linq.Expressions.Expression<Func<Order, int>>)(o => o.Number));

            Assert.AreEqual("'Number' must be greater than 0.", resolver.GetErrorMessage(typeof(Order), expression, new GreaterThanRule<int>(0, false), new object[] { 0 }));
            Assert.IsNull(resolver.GetErrorMessage(typeof(Order), expression, null, new object[0]), "No rule means 'is a message configured?', so no default.");
        }
    }
}
