using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpearSoft.RulesEngine.Fluent;

namespace SpearSoft.RulesEngine.Tests
{
    [TestFixture]
    public class OneOfTests
    {
        private class Thing
        {
            public string Status { get; set; }
        }

        private static ValidationReport Validate(IEngine engine, object value)
        {
            var report = new ValidationReport(engine);
            report.Validate(value);
            return report;
        }

        [Test]
        public void MustBeOneOfAnIQueryableRunsAQueryInsteadOfLoadingIt()
        {
            var statuses = new RecordingQueryable<string>("Open", "Closed");
            var builder = new FluentBuilder();
            builder.For<Thing>().Setup(t => t.Status).MustBeOneOf(statuses);
            var engine = builder.Build();

            Assert.IsTrue(engine.Validate(new Thing { Status = "Open" }));
            Assert.IsTrue(engine.Validate(new Thing { Status = "Closed" }));
            Assert.IsFalse(engine.Validate(new Thing { Status = "Bogus" }));

            CollectionAssert.AreEqual(new[] { "Contains", "Contains", "Contains" }, statuses.ExecutedMethods);
            Assert.AreEqual(0, statuses.Enumerations);
        }

        [Test]
        public void MustNotBeOneOfAnIQueryableRunsAQuery()
        {
            var banned = new RecordingQueryable<string>("Deleted");
            var builder = new FluentBuilder();
            builder.For<Thing>().Setup(t => t.Status).MustNotBeOneOf(banned);
            var engine = builder.Build();

            Assert.IsTrue(engine.Validate(new Thing { Status = "Open" }));
            Assert.IsFalse(engine.Validate(new Thing { Status = "Deleted" }));
            Assert.AreEqual(0, banned.Enumerations);
        }

        [Test]
        public void CustomComparerOnAnIQueryableFallsBackToEnumerating()
        {
            var statuses = new RecordingQueryable<string>("Open");
            var builder = new FluentBuilder();
            builder.For<Thing>().Setup(t => t.Status).MustBeOneOf(statuses, StringComparer.OrdinalIgnoreCase);

            Assert.IsTrue(builder.Build().Validate(new Thing { Status = "OPEN" }));
            CollectionAssert.IsEmpty(statuses.ExecutedMethods, "A custom comparer can't be translated into a query.");
            Assert.AreEqual(1, statuses.Enumerations);
        }

        [Test]
        public void MessageListsTheValuesAndTheRejectedValue()
        {
            var builder = new FluentBuilder();
            builder.For<Thing>()
                .Setup(t => t.Status)
                    .MustBeOneOf(new List<string> { "Open", "Closed" })
                    .WithMessage("'{1}' is not one of: {0}");
            var thing = new Thing { Status = "Bogus" };

            var report = Validate(builder.Build(), thing);

            Assert.AreEqual("'Bogus' is not one of: Open, Closed", report.GetErrorMessage(thing, t => t.Status));
        }

        [Test]
        public void LongListsAreShortenedInMessages()
        {
            var builder = new FluentBuilder();
            builder.For<Thing>().Setup(t => t.Status).MustBeOneOf(Enumerable.Range(1, 25).Select(i => "S" + i)).WithMessage("{0}");
            var thing = new Thing { Status = "Bogus" };

            var report = Validate(builder.Build(), thing);

            //A lazy sequence isn't enumerated past the limit just to count the rest.
            Assert.AreEqual("S1, S2, S3, S4, S5, S6, S7, S8, S9, S10, ...", report.GetErrorMessage(thing, t => t.Status));
        }

        [Test]
        public void LongCollectionsSayHowManyValuesAreLeftOut()
        {
            var builder = new FluentBuilder();
            builder.For<Thing>().Setup(t => t.Status).MustBeOneOf(Enumerable.Range(1, 25).Select(i => "S" + i).ToList()).WithMessage("{0}");
            var thing = new Thing { Status = "Bogus" };

            var report = Validate(builder.Build(), thing);

            Assert.AreEqual("S1, S2, S3, S4, S5, S6, S7, S8, S9, S10, ... (15 more)", report.GetErrorMessage(thing, t => t.Status));
        }

        [Test]
        public void ShortenedListsStopReadingTheSourceAfterTheLimit()
        {
            int read = 0;
            var source = Enumerable.Range(1, 1000).Select(i => { read++; return "S" + i; });
            var builder = new FluentBuilder();
            builder.For<Thing>().Setup(t => t.Status).MustNotBeOneOf(source).WithMessage("{0}");
            var thing = new Thing { Status = "S1" };

            var report = Validate(builder.Build(), thing);
            read = 0;
            report.GetErrorMessage(thing, t => t.Status);

            Assert.AreEqual(11, read);
        }

        [Test]
        public void TheSourceStaysLive()
        {
            var allowed = new List<string> { "Open" };
            var builder = new FluentBuilder();
            builder.For<Thing>().Setup(t => t.Status).MustBeOneOf(allowed);
            var engine = builder.Build();

            Assert.IsFalse(engine.Validate(new Thing { Status = "Closed" }));
            allowed.Add("Closed");
            Assert.IsTrue(engine.Validate(new Thing { Status = "Closed" }));
        }

        [Test]
        public void HashSetIsOnlyUsedDirectlyWhenItsComparerMatches()
        {
            var caseInsensitive = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Open" };
            var defaultBuilder = new FluentBuilder();
            defaultBuilder.For<Thing>().Setup(t => t.Status).MustBeOneOf(caseInsensitive);
            var ignoreCaseBuilder = new FluentBuilder();
            ignoreCaseBuilder.For<Thing>().Setup(t => t.Status).MustBeOneOf(caseInsensitive, StringComparer.OrdinalIgnoreCase);

            //Unchanged behaviour: the rule's comparer (default = case-sensitive) decides, not the set's.
            Assert.IsFalse(defaultBuilder.Build().Validate(new Thing { Status = "OPEN" }));
            Assert.IsTrue(ignoreCaseBuilder.Build().Validate(new Thing { Status = "OPEN" }));
        }
    }
}
