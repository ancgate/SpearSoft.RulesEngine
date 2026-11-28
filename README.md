# SpearSoft.RulesEngine  
##### Rules Engine

##### Note - SpearSoft.RulesEngine is a fork of the original RulesEngine that was published by athoma13 on CodePlex but has not been maintained for some time and was not ported (as far as I can tell) to another public source management system before CodePlex was shutdown.  The original but archived source can be found [here](https://archive.codeplex.com/?p=rulesengine).  I also changed the namespace on this version from RulesEngine to SpearSoft.RulesEngine to prevent namespace collisions. Also, this version has already been ported to target .net core 2.1 and the library is targeting .net standard 2.0. 

Rules Engine is a C# project that makes it easier for developers to define business rules on domain objects without coupling the domain object to the business rule. The rules engine supports cross-field validation and conditional validation. Rules are interface-based and are easily extensible. Rules can be added using a fluent interface.

## What is Rules Engine
Rules Engine is a . NET C# project that validates business logic by defining a bunch of rules for your data classes. Rules are defined using a fluent-interface (fluent validation) helper class, and not by decorating your existing objects with attributes, therefore de-coupling validation logic from data (or domain) classes.
##Features
  * __Rules are inheritable.__ Defining RuleX for TypeA will also apply to TypeB (given that TypeB inherits from Type A) Details.
  * __Rules are extensible.__ Creating custom rules are only a matter of implementing an interface. Details
  * __Conditional validation.__ When defining rules, it is possible to have different rules given different conditions. E.g. Not Null Rule only applies to FieldA when FieldB > 100. Details
  * __Cross-Field validation.__ Defining a rule that FieldA must be greater than FieldB comes very naturally with the fluent-interface helper class. Details
  * __Fluent-Interface.__ Adding rules to objects is done by a fluent-interface helper class. Details
  * __Error Messages.__ Defining error messages can be done at the same time as defining your rules (Or separately). They can apply to the Class, A Property of that class, or a Rule for that property. Details
## Severity, error codes and property paths
Every failure is a `ValidationError` with a `Severity`, an `ErrorCode` (defaults to the rule's `RuleKind`, e.g. `LessThanRule`) and a `PropertyPath` such as `Customer.Name` or `Lines[2].Quantity`.

```csharp
builder.For<Order>()
    .Setup(o => o.Quantity)
        .MustBeGreaterThan(0).WithErrorCode("ORD-001").WithMessage("Quantity must be positive")
        .MustBeLessThan(1000).WithSeverity(Severity.Warning).WithErrorCode("ORD-002");

var report = new ValidationReport(engine);
report.Validate(order);
foreach (var error in report.Errors)          // all severities, in order
    Console.WriteLine($"{error.PropertyPath} {error.ErrorCode} {error.Severity}: {report.GetErrorMessage(error)}");
```

Only `Severity.Error` makes `HasErrors` true; warnings and infos are reported but don't fail validation, short-circuit it, or stop later rules on the same field.

## Default messages
Every rule has a default message, used when no `WithMessage` (rule, property or class level) applies:

```
'Customer.Name' is required.
'Lines[1].Quantity' must be greater than 0.
'Password' must be equal to 'ConfirmPassword'.      // cross-field rules name the other property, never its value
'Tags' must have at least 2 item(s), but has 1.
```

Templates use `{0}`, `{1}`, ... for the rule's arguments, `{PropertyName}` for the property path and `{OtherPropertyName}` for the property a cross-field rule compares with. The tokens work in `WithMessage` too. To change, localize or turn them off:

```csharp
builder.DefaultMessages[RuleKinds.NotNullRule] = "{PropertyName} is required";   // per rule kind (custom rules too)
builder.DefaultMessages.Fallback = "'{PropertyName}' is invalid.";                // rule kinds without a template
builder.DefaultMessages = new MyLocalizedMessages();                              // subclass, override GetTemplate
builder.DefaultMessages = null;                                                   // off: no message unless configured
```

## Collections
`SetupEach` runs rules once per element. It accepts `List<T>`, `T[]`, `IReadOnlyList<T>`, `IEnumerable<T>`, `IQueryable<T>` and so on, and reports errors as `Tags[3]`. Cross-field rules after `SetupEach` see an `ElementContext` with `Value`, `Index` and `Parent`.

```csharp
builder.For<Order>()
    .Setup(o => o.Lines)
        .MustNotBeEmpty()
        .MustHaveCountBetween(1, 50)
        .CallValidateForEachElement()                          // rules from For<Line>(), paths like "Lines[2].Quantity"
    .SetupEach(o => o.Lines).MustBeUniqueBy(l => l.Sku)
    .SetupEach(o => o.Tags)
        .MustNotBeNullOrEmpty()
        .MustBeUnique(StringComparer.OrdinalIgnoreCase)
    .SetupEach(o => o.Quantities)
        .MustBeLessThanOrEqualTo(x => x.Parent.MaxQuantity)
    .Setup(o => o.Status)
        .MustBeOneOf(db.Statuses.Select(s => s.Code));        // IQueryable: checked with a query, not loaded
```

`MustBeOneOf`, `MustNotBeOneOf`, `MustContain`, `MustNotBeEmpty` and the count rules run as queries on an `IQueryable` (unless you pass a custom comparer). Validation is synchronous, so each of those is a blocking database call.

## ASP.NET Mvc
An asp.net Mvc bridge is available for download. To use, create an instance of MvcValidationReport in one of your controllers, passing it your ModelState, Validate the model and that's it. The report will populate ModelState with error messages (if any). No more Attribute-Style validation.

NOTE: This does not support client-side validation.
