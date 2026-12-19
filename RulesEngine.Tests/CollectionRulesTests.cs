using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpearSoft.RulesEngine.Fluent;
using SpearSoft.RulesEngine.Rules;

namespace SpearSoft.RulesEngine.Tests
{
    [TestFixture]
    public class CollectionRulesTests
    {
        private class Line
        {
            public string Sku { get; set; }
            public int Quantity { get; set; }
        }

        private class Order
        {
            public int MaxQuantity { get; set; }
            public bool IsExport { get; set; }
            public List<string> Tags { get; set; }
            public string[] Codes { get; set; }
            public IReadOnlyList<int> Scores { get; set; }
            public IQueryable<string> Queried { get; set; }
            public List<Line> Lines { get; set; }
            public IReadOnlyList<Line> ReadOnlyLines { get; set; }
            public HashSet<string> Set { get; set; }
        }

        private static ValidationReport Validate(IEngine engine, object value)
        {
            var report = new ValidationReport(engine);
            report.Validate(value);
            return report;
        }

        private static string[] Paths(ValidationReport report)
        {
            return report.Errors.Select(e => e.PropertyPath).ToArray();
        }

        #region SetupEach
        [Test]
        public void SetupEachWorksForListArrayReadOnlyListAndQueryable()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .SetupEach(o => o.Tags).MustNotBeNullOrEmpty()
                .SetupEach(o => o.Codes).MustNotBeNullOrEmpty()
                .SetupEach(o => o.Scores).MustBeGreaterThan(0)
                .SetupEach(o => o.Queried).MustNotBeNullOrEmpty();

            var order = new Order
            {
                Tags = new List<string> { "a", "", "c", null },
                Codes = new[] { "", "x" },
                Scores = new[] { 1, 2, 0 },
                Queried = new[] { "ok", "" }.AsQueryable(),
            };

            var report = Validate(builder.Build(), order);

            CollectionAssert.AreEqual(new[] { "Tags[1]", "Tags[3]", "Codes[0]", "Scores[2]", "Queried[1]" }, Paths(report));
            Assert.IsTrue(report.Errors.All(e => ReferenceEquals(e.Value, order)), "Element errors are reported on the owning object.");
        }

        [Test]
        public void SetupEachSupportsCrossFieldRulesOnElements()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .SetupEach(o => o.Scores)
                    .MustBeBetween(1, 10)
                    .MustBeLessThanOrEqualTo(x => x.Parent.MaxQuantity);
            var engine = builder.Build();

            var outOfRange = Validate(engine, new Order { MaxQuantity = 100, Scores = new[] { 5, 11, 0 } });
            CollectionAssert.AreEqual(new[] { "Scores[1]", "Scores[2]" }, Paths(outOfRange));
            Assert.IsTrue(outOfRange.Errors.All(e => e.ErrorCode == RuleKinds.BetweenRule));

            var aboveParentMax = Validate(engine, new Order { MaxQuantity = 6, Scores = new[] { 5, 7 } });
            CollectionAssert.AreEqual(new[] { "Scores[1]" }, Paths(aboveParentMax));
            Assert.AreEqual(RuleKinds.LessThanOrEqualToRule, aboveParentMax.Errors.Single().ErrorCode);
        }

        [Test]
        public void SetupEachMessagesSeverityAndErrorCodes()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .SetupEach(o => o.Tags)
                    .MustNotBeNullOrEmpty().WithMessage("Tags can't be empty").WithErrorCode("TAG-EMPTY")
                    .MustMatchRegex("^[a-z]+$").WithSeverity(Severity.Warning);
            var order = new Order { Tags = new List<string> { "ok", "", "Not-Lower" } };

            var report = Validate(builder.Build(), order);

            Assert.AreEqual("Tags can't be empty", report.GetErrorMessage(order, o => o.Tags));
            var error = report.Errors.Single(e => e.Severity == Severity.Error);
            Assert.AreEqual("TAG-EMPTY", error.ErrorCode);
            Assert.AreEqual("Tags[1]", error.PropertyPath);
            var warning = report.Errors.Single(e => e.Severity == Severity.Warning);
            Assert.AreEqual("Tags[2]", warning.PropertyPath);
        }

        [Test]
        public void SetupEachShortCircuitsPerElement()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .SetupEach(o => o.Tags)
                    .MustNotBeNull()
                    .MustNotBeNullOrEmpty();
            var engine = builder.Build();
            var order = new Order { Tags = new List<string> { null, "", null } };

            var report = Validate(engine, order);
            //FieldShortCircuit: a null element stops at MustNotBeNull; the empty one still reaches MustNotBeNullOrEmpty.
            CollectionAssert.AreEqual(new[] { "Tags[0]", "Tags[1]", "Tags[2]" }, Paths(report));
            CollectionAssert.AreEqual(new[] { RuleKinds.NotNullRule, RuleKinds.NotNullOrEmpty, RuleKinds.NotNullRule }, report.Errors.Select(e => e.ErrorCode).ToArray());

            var shortCircuit = new ValidationReport(engine);
            engine.Validate(order, shortCircuit, ValidationReportDepth.ShortCircuit);
            CollectionAssert.AreEqual(new[] { "Tags[0]" }, Paths(shortCircuit));

            var all = new ValidationReport(engine);
            engine.Validate(order, all, ValidationReportDepth.All);
            Assert.AreEqual(5, all.Errors.Count);
        }

        [Test]
        public void LaterSetupEachGroupsOnlySkipElementsThatFailed()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .SetupEach(o => o.Tags).MustNotBeNull()
                .SetupEach(o => o.Tags).MustNotBeNullOrEmpty();
            var order = new Order { Tags = new List<string> { null, "" } };

            var report = Validate(builder.Build(), order);

            //Tags[0] failed in the first group, so the second skips it; Tags[1] passed the first group and is still checked.
            CollectionAssert.AreEqual(new[] { "Tags[0]", "Tags[1]" }, Paths(report));
            CollectionAssert.AreEqual(new[] { RuleKinds.NotNullRule, RuleKinds.NotNullOrEmpty }, report.Errors.Select(e => e.ErrorCode).ToArray());
        }

        [Test]
        public void AFailedCollectionSkipsItsElementRules()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .Setup(o => o.Tags).MustPassGenericRule(t => t.Count <= 2)
                .SetupEach(o => o.Tags).MustNotBeNullOrEmpty();
            var order = new Order { Tags = new List<string> { "", "", "" } };

            var report = Validate(builder.Build(), order);

            CollectionAssert.AreEqual(new[] { "Tags" }, Paths(report));
        }

        [Test]
        public void SetupEachSkipsNullCollectionsAndContinuesTheChain()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .Setup(o => o.Tags).MustNotBeNull()
                .SetupEach(o => o.Tags).MustNotBeNullOrEmpty()
                .Setup(o => o.MaxQuantity).MustBeGreaterThan(0);

            var report = Validate(builder.Build(), new Order { Tags = null, MaxQuantity = 0 });

            CollectionAssert.AreEqual(new[] { "Tags", "MaxQuantity" }, Paths(report));
        }

        [Test]
        public void SetupEachInsideIfOnlyRunsWhenTheConditionHolds()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .If(o => o.IsExport)
                    .SetupEach(o => o.Codes).MustMatchRegex("^[A-Z]{2}$")
                .Else()
                    .SetupEach(o => o.Codes).MustNotBeNullOrEmpty()
                .EndIf();
            var engine = builder.Build();

            Assert.IsFalse(engine.Validate(new Order { IsExport = true, Codes = new[] { "US", "usa" } }));
            Assert.IsTrue(engine.Validate(new Order { IsExport = false, Codes = new[] { "US", "usa" } }));
            Assert.IsFalse(engine.Validate(new Order { IsExport = false, Codes = new[] { "" } }));
        }

        [Test]
        public void SetupEachEnumeratesAQueryableOncePerValidation()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .SetupEach(o => o.Queried)
                    .MustNotBeNullOrEmpty()
                    .MustMatchRegex("^[a-z]+$");
            var source = new RecordingQueryable<string>("a", "b", "c");

            Validate(builder.Build(), new Order { Queried = source });

            Assert.AreEqual(1, source.Enumerations);
        }
        #endregion

        #region Uniqueness
        [Test]
        public void MustBeUniqueReportsOnlyTheRepeats()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .SetupEach(o => o.Tags).MustBeUnique().WithMessage("'{0}' is already at position {1}");
            var order = new Order { Tags = new List<string> { "a", "b", "a", null, "b", null } };

            var report = Validate(builder.Build(), order);

            CollectionAssert.AreEqual(new[] { "Tags[2]", "Tags[4]", "Tags[5]" }, Paths(report));
            Assert.AreEqual("'a' is already at position 0", report.GetErrorMessage(report.Errors[0]));
            Assert.AreEqual(RuleKinds.UniqueRule, report.Errors[0].ErrorCode);
        }

        [Test]
        public void MustBeUniqueWithComparerAndMustBeUniqueBy()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .SetupEach(o => o.Tags).MustBeUnique(StringComparer.OrdinalIgnoreCase)
                .SetupEach(o => o.Lines).MustBeUniqueBy(l => l.Sku);
            var order = new Order
            {
                Tags = new List<string> { "Red", "RED" },
                Lines = new List<Line> { new Line { Sku = "A" }, null, new Line { Sku = "B" }, null, new Line { Sku = "A" } },
            };

            var report = Validate(builder.Build(), order);

            CollectionAssert.AreEqual(new[] { "Tags[1]", "Lines[4]" }, Paths(report), "Null lines are skipped by MustBeUniqueBy.");
        }

        [Test]
        public void MustBeUniqueByOnlySeesElementsThatPassedTheEarlierRules()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .SetupEach(o => o.Lines)
                    .MustPassGenericRule(l => l.Sku != null)
                    .MustBeUniqueBy(l => l.Sku.ToUpperInvariant());
            var order = new Order { Lines = new List<Line> { new Line { Sku = "a" }, new Line { Sku = null }, new Line { Sku = "A" } } };

            //The key selector would throw on the null Sku: it must not run for an element stopped by MustPassGenericRule.
            var report = Validate(builder.Build(), order);

            CollectionAssert.AreEqual(new[] { "Lines[1]", "Lines[2]" }, Paths(report));
            CollectionAssert.AreEqual(new[] { RuleKinds.GenericRule, RuleKinds.UniqueRule }, report.Errors.Select(e => e.ErrorCode).ToArray());
            CollectionAssert.AreEqual(new object[] { "A", 0 }, report.Errors[1].ValidationArguments);
        }

        [Test]
        public void UniqueRuleOnAStandaloneContextComparesWithEveryEarlierElement()
        {
            var items = new[] { "x", "y", "x" };
            var rule = new UniqueRule<Order, string, string>(s => s, null);

            Assert.IsTrue(rule.Validate(new ElementContext<Order, string>(null, "y", 1, items)).IsValid);
            var result = rule.Validate(new ElementContext<Order, string>(null, "x", 2, items));
            Assert.IsFalse(result.IsValid);
            CollectionAssert.AreEqual(new object[] { "x", 0 }, result.Arguments);
        }
        #endregion

        #region Collection-level rules
        [Test]
        public void MustNotBeEmpty()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .Setup(o => o.Tags).MustNotBeEmpty()
                .Setup(o => o.Set).MustNotBeEmpty()
                .Setup(o => o.ReadOnlyLines).MustNotBeEmpty();
            var engine = builder.Build();

            var empty = Validate(engine, new Order { Tags = new List<string>(), Set = null, ReadOnlyLines = new Line[0] });
            CollectionAssert.AreEqual(new[] { "Tags", "Set", "ReadOnlyLines" }, Paths(empty));
            Assert.IsTrue(empty.Errors.All(e => e.ErrorCode == RuleKinds.NotEmptyRule));

            Assert.IsTrue(engine.Validate(new Order { Tags = new List<string> { "x" }, Set = new HashSet<string> { "y" }, ReadOnlyLines = new[] { new Line() } }));
        }

        [Test]
        public void CountRulesAndMessageArguments()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .Setup(o => o.Tags).MustHaveCountBetween(1, 3).WithMessage("Between {0} and {1} tags, got {2}")
                .Setup(o => o.Codes).MustHaveMinCount(2)
                .Setup(o => o.Scores).MustHaveMaxCount(1);
            var engine = builder.Build();
            var order = new Order { Tags = new List<string> { "a", "b", "c", "d" }, Codes = new[] { "x" }, Scores = new[] { 1, 2 } };

            var report = Validate(engine, order);

            CollectionAssert.AreEqual(new[] { "Tags", "Codes", "Scores" }, Paths(report));
            Assert.AreEqual("Between 1 and 3 tags, got 4", report.GetErrorMessage(order, o => o.Tags));
            Assert.IsTrue(engine.Validate(new Order { Tags = new List<string> { "a" }, Codes = new[] { "x", "y" }, Scores = new int[0] }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CountRule<List<string>>(3, 1));
        }

        [Test]
        public void MustContain()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .Setup(o => o.Tags).MustContain("primary")
                .Setup(o => o.Codes).MustContain("us", StringComparer.OrdinalIgnoreCase);
            var engine = builder.Build();

            Assert.IsTrue(engine.Validate(new Order { Tags = new List<string> { "x", "primary" }, Codes = new[] { "US" } }));
            var report = Validate(engine, new Order { Tags = new List<string> { "x" }, Codes = null });
            CollectionAssert.AreEqual(new[] { "Tags", "Codes" }, Paths(report));
        }

        [Test]
        public void CollectionRulesRunAsQueriesOnIQueryable()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .Setup(o => o.Queried)
                    .MustNotBeEmpty()
                    .MustHaveMaxCount(5)
                    .MustContain("b");
            var source = new RecordingQueryable<string>("a", "b");

            var report = Validate(builder.Build(), new Order { Queried = source });

            Assert.IsFalse(report.HasErrors);
            CollectionAssert.AreEqual(new[] { "Any", "Count", "Contains" }, source.ExecutedMethods);
            Assert.AreEqual(0, source.Enumerations, "Nothing should be loaded into memory.");
        }
        #endregion

        #region Fixes to existing behaviour
        [Test]
        public void CollectionMessageWorksForInterfaceTypedCollections()
        {
            var builder = new FluentBuilder();
            builder.For<Line>().Setup(l => l.Quantity).MustBeGreaterThan(0);
            builder.For<Order>()
                .Setup(o => o.Lines).WithMessage("Some lines are invalid").CallValidateForEachElement()
                .Setup(o => o.ReadOnlyLines).WithMessage("Some read-only lines are invalid").CallValidateForEachElement();
            var order = new Order
            {
                Lines = new List<Line> { new Line { Quantity = 0 } },
                ReadOnlyLines = new List<Line> { new Line { Quantity = 0 } },
            };

            var report = Validate(builder.Build(), order);

            Assert.AreEqual("Some lines are invalid", report.GetErrorMessage(order, o => o.Lines));
            Assert.AreEqual("Some read-only lines are invalid", report.GetErrorMessage(order, o => o.ReadOnlyLines));
        }

        [Test]
        public void CollectionMessageToleratesNullElements()
        {
            var builder = new FluentBuilder();
            builder.For<Line>().Setup(l => l.Quantity).MustBeGreaterThan(0);
            builder.For<Order>().Setup(o => o.Lines).WithMessage("Some lines are invalid").CallValidateForEachElement();
            var order = new Order { Lines = new List<Line> { null, new Line { Quantity = 0 } } };

            var report = Validate(builder.Build(), order);

            Assert.AreEqual("Some lines are invalid", report.GetErrorMessage(order, o => o.Lines));
        }
        #endregion
    }
}
