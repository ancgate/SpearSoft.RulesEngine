using System;
using System.Linq;
using NUnit.Framework;
using SpearSoft.RulesEngine.Fluent;
using SpearSoft.RulesEngine.Rules;

namespace SpearSoft.RulesEngine.Tests
{
    [TestFixture]
    public class SeverityAndErrorCodeTests
    {
        private class Item
        {
            public int A { get; set; }
            public int B { get; set; }
            public string Name { get; set; }
        }

        private static ValidationReport Validate(IEngine engine, object value)
        {
            var report = new ValidationReport(engine);
            report.Validate(value);
            return report;
        }

        [Test]
        public void ErrorCodeDefaultsToRuleKindAndSeverityToError()
        {
            var builder = new FluentBuilder();
            builder.For<Item>().Setup(i => i.A).MustBeLessThan(10);

            var report = Validate(builder.Build(), new Item { A = 11 });

            var error = report.Errors.Single();
            Assert.AreEqual(RuleKinds.LessThanRule, error.ErrorCode);
            Assert.AreEqual(Severity.Error, error.Severity);
            Assert.IsTrue(report.HasErrors);
        }

        [Test]
        public void WithErrorCodeAndWithSeverityAreAppliedToTheRuleTheyFollow()
        {
            var builder = new FluentBuilder();
            builder.For<Item>()
                .Setup(i => i.A)
                    .MustBeLessThan(10).WithErrorCode("ITEM-001").WithSeverity(Severity.Warning)
                    .MustNotEqual(20).WithErrorCode("ITEM-002");

            var report = Validate(builder.Build(), new Item { A = 20 });

            Assert.AreEqual(2, report.Errors.Count, "A warning must not stop later rules on the same field.");
            Assert.AreEqual("ITEM-001", report.Errors[0].ErrorCode);
            Assert.AreEqual(Severity.Warning, report.Errors[0].Severity);
            Assert.AreEqual("ITEM-002", report.Errors[1].ErrorCode);
            Assert.AreEqual(Severity.Error, report.Errors[1].Severity);
        }

        [Test]
        public void AnErrorStillStopsLaterRulesOnTheSameField()
        {
            var builder = new FluentBuilder();
            builder.For<Item>()
                .Setup(i => i.A)
                    .MustBeLessThan(10)
                    .MustNotEqual(20).WithSeverity(Severity.Warning);

            var report = Validate(builder.Build(), new Item { A = 20 });

            Assert.AreEqual(RuleKinds.LessThanRule, report.Errors.Single().ErrorCode, "Unchanged FieldShortCircuit behaviour.");
        }

        [Test]
        public void WarningsDoNotMakeTheObjectInvalid()
        {
            var builder = new FluentBuilder();
            builder.For<Item>()
                .Setup(i => i.A)
                    .MustBeLessThan(10).WithSeverity(Severity.Warning)
                .Setup(i => i.B)
                    .MustBeLessThan(10).WithSeverity(Severity.Info);
            var engine = builder.Build();
            var item = new Item { A = 11, B = 11 };

            var report = Validate(engine, item);

            Assert.IsFalse(report.HasErrors);
            Assert.IsTrue(report.HasWarnings);
            Assert.AreEqual(2, report.Errors.Count);
            Assert.IsTrue(engine.Validate(item), "engine.Validate(object) must ignore warnings and infos.");
            Assert.IsFalse(report.HasError(item, new EquatableExpression((System.Linq.Expressions.Expression<Func<Item, int>>)(i => i.A))));
        }

        [Test]
        public void WarningDoesNotShortCircuitValidation()
        {
            var builder = new FluentBuilder();
            builder.For<Item>()
                .Setup(i => i.A).MustBeLessThan(10).WithSeverity(Severity.Warning)
                .Setup(i => i.B).MustBeLessThan(10);
            var report = new ValidationReport(builder.Build());

            builder.Build().Validate(new Item { A = 11, B = 11 }, report, ValidationReportDepth.ShortCircuit);

            Assert.AreEqual(2, report.Errors.Count, "ShortCircuit should only stop on an error, not on the warning before it.");
            Assert.IsTrue(report.HasErrors);
        }

        [Test]
        public void WithSeverityAfterWithMessageStillUpdatesTheRule()
        {
            var builder = new FluentBuilder();
            builder.For<Item>()
                .Setup(i => i.A)
                    .MustBeLessThan(10)
                    .WithMessage("A should be less than {0}")
                    .WithSeverity(Severity.Warning)
                    .WithErrorCode("A-LT");

            var report = Validate(builder.Build(), new Item { A = 11 });

            var warning = report.Errors.Single();
            Assert.AreEqual(Severity.Warning, warning.Severity);
            Assert.AreEqual("A-LT", warning.ErrorCode);
            Assert.AreEqual("A should be less than 10", report.GetErrorMessage(warning));
        }

        [Test]
        public void SettingsDoNotLeakIntoTheNextRuleOrSetup()
        {
            var builder = new FluentBuilder();
            builder.For<Item>()
                .Setup(i => i.A)
                    .MustBeLessThan(10).WithErrorCode("FIRST").WithSeverity(Severity.Warning)
                    .MustNotEqual(20)
                .Setup(i => i.B)
                    .MustBeLessThan(10);

            var report = Validate(builder.Build(), new Item { A = 20, B = 20 });

            Assert.AreEqual(3, report.Errors.Count);
            Assert.AreEqual(RuleKinds.NotEqualRule, report.Errors[1].ErrorCode);
            Assert.AreEqual(Severity.Error, report.Errors[1].Severity);
            Assert.AreEqual(RuleKinds.LessThanRule, report.Errors[2].ErrorCode);
            Assert.AreEqual(Severity.Error, report.Errors[2].Severity);
        }

        [Test]
        public void WithSeverityWithoutARuleThrows()
        {
            var builder = new FluentBuilder();
            Assert.Throws<InvalidOperationException>(() => builder.For<Item>().Setup(i => i.A).WithSeverity(Severity.Warning));
            Assert.Throws<InvalidOperationException>(() => new FluentBuilder().For<Item>().WithErrorCode("X"));
            Assert.Throws<InvalidOperationException>(() => new FluentBuilder().For<Item>()
                .Setup(i => i.A).MustBeLessThan(10)
                .If(i => i.B > 0).WithErrorCode("X"));
        }

        [Test]
        public void WorksInsideIfElseBlocks()
        {
            var builder = new FluentBuilder();
            builder.For<Item>()
                .If(i => i.B > 0)
                    .Setup(i => i.A).MustBeLessThan(10).WithErrorCode("IF")
                .Else()
                    .Setup(i => i.A).MustBeLessThan(5).WithErrorCode("ELSE").WithSeverity(Severity.Warning)
                .EndIf();
            var engine = builder.Build();

            var ifReport = Validate(engine, new Item { A = 11, B = 1 });
            Assert.AreEqual("IF", ifReport.Errors.Single().ErrorCode);
            Assert.AreEqual(Severity.Error, ifReport.Errors.Single().Severity);

            var elseReport = Validate(engine, new Item { A = 6, B = 0 });
            Assert.AreEqual("ELSE", elseReport.Errors.Single().ErrorCode);
            Assert.AreEqual(Severity.Warning, elseReport.Errors.Single().Severity);
        }

        [Test]
        public void ErrorMessagesOnlyIncludeErrors()
        {
            var builder = new FluentBuilder();
            builder.For<Item>()
                .Setup(i => i.A).MustBeLessThan(10).WithMessage("A is too big").WithSeverity(Severity.Warning)
                .Setup(i => i.B).MustBeLessThan(10).WithMessage("B is too big");
            var item = new Item { A = 11, B = 11 };

            var report = Validate(builder.Build(), item);

            CollectionAssert.AreEqual(new[] { "B is too big" }, report.GetErrorMessages());
            Assert.IsNull(report.GetErrorMessage(item, i => i.A), "A only has a warning.");
            var warnings = report.Errors.Where(e => e.Severity == Severity.Warning).Select(report.GetErrorMessage).ToArray();
            CollectionAssert.AreEqual(new[] { "A is too big" }, warnings);
        }
    }
}
