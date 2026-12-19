using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpearSoft.RulesEngine.Fluent;

namespace SpearSoft.RulesEngine.Tests
{
    [TestFixture]
    public class PropertyPathTests
    {
        private class Address
        {
            public string City { get; set; }
        }
        private class Customer
        {
            public string Name { get; set; }
            public Address Address { get; set; }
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
            public IReadOnlyList<Line> ReadOnlyLines { get; set; }
        }

        private static string[] Paths(IEngine engine, object value)
        {
            var report = new ValidationReport(engine);
            report.Validate(value);
            return report.Errors.Select(e => e.PropertyPath).ToArray();
        }

        [Test]
        public void SimpleAndNestedProperties()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .Setup(o => o.Number).MustBeGreaterThan(0)
                .Setup(o => o.Customer.Name).MustNotBeNull();

            var paths = Paths(builder.Build(), new Order { Customer = new Customer() });

            CollectionAssert.AreEqual(new[] { "Number", "Customer.Name" }, paths);
        }

        [Test]
        public void ClassLevelRuleHasEmptyPath()
        {
            var builder = new FluentBuilder();
            builder.For<Order>().MustPassGenericRule(o => o.Number > 0);

            CollectionAssert.AreEqual(new[] { "" }, Paths(builder.Build(), new Order()));
        }

        [Test]
        public void CallValidatePrefixesNestedObjectPaths()
        {
            var builder = new FluentBuilder();
            builder.For<Address>().Setup(a => a.City).MustNotBeNull();
            builder.For<Customer>()
                .Setup(c => c.Name).MustNotBeNull()
                .Setup(c => c.Address).CallValidate();
            builder.For<Order>().Setup(o => o.Customer).CallValidate();

            var paths = Paths(builder.Build(), new Order { Customer = new Customer { Address = new Address() } });

            CollectionAssert.AreEquivalent(new[] { "Customer.Name", "Customer.Address.City" }, paths);
        }

        [Test]
        public void CallValidateForEachElementAddsTheIndex()
        {
            var builder = new FluentBuilder();
            builder.For<Line>().Setup(l => l.Quantity).MustBeGreaterThan(0);
            builder.For<Order>()
                .Setup(o => o.Lines).CallValidateForEachElement()
                .Setup(o => o.ReadOnlyLines).CallValidateForEachElement();

            var order = new Order
            {
                Lines = new List<Line> { new Line { Quantity = 1 }, new Line { Quantity = 0 } },
                ReadOnlyLines = new[] { new Line { Quantity = 0 }, new Line { Quantity = 2 } },
            };

            CollectionAssert.AreEqual(new[] { "Lines[1].Quantity", "ReadOnlyLines[0].Quantity" }, Paths(builder.Build(), order));
        }

        [Test]
        public void BlameUsesTheBlamedMember()
        {
            var builder = new FluentBuilder();
            builder.For<Order>()
                .Setup(o => o.Number)
                    .Blame(o => o.Customer, c => c.Name)
                    .MustBeGreaterThan(0);

            CollectionAssert.AreEqual(new[] { "Customer.Name" }, Paths(builder.Build(), new Order { Customer = new Customer() }));
        }
    }
}
