using ArchUnitNET.Domain;
using ArchUnitNET.Fluent.Syntax.Elements.Types;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnit;
using Xunit.Abstractions;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace RiverBooks.Payments.Tests;

public class InfrastructureDependencyTests
{
  private readonly ITestOutputHelper _outputHelper;

  public InfrastructureDependencyTests(ITestOutputHelper outputHelper)
  {
    _outputHelper = outputHelper;
  }

  private static readonly Architecture Architecture =
    new ArchLoader()
      .LoadAssemblies(typeof(Payments.AssemblyInfo).Assembly)
      .Build();

  [Fact]
  public void DomainTypesShouldNotReferenceInfrastructure()
  {
    var domainTypes = Types().That()
      .ResideInNamespace("RiverBooks.Payments.Domain.*",
        useRegularExpressions: true)
      .As("Payments Domain Types");

    var infrastructureTypes = Types().That()
      .ResideInNamespace("RiverBooks.Payments.Infrastructure.*",
        useRegularExpressions: true)
      .As("Payments Infrastructure Types");

    var rule = domainTypes.Should().NotDependOnAny(infrastructureTypes);

    rule.Check(Architecture);
  }
}
