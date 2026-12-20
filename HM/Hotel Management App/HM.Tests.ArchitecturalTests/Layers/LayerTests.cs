using FluentAssertions;
using HM.Application.Abstractions.Messaging;
using HM.Domain.Abstractions;
using HM.Infrastructure;
using NetArchTest.Rules;
using Xunit;

namespace HM.Tests.ArchitecturalTests.Layers;

public class LayerTests
{
    private const string DomainNamespace = "HM.Domain";
    private const string ApplicationNamespace = "HM.Application";
    private const string InfrastructureNamespace = "HM.Infrastructure";

    // A prefix: it covers both front ends, HM.Presentation.WebUI and HM.Presentation.WPF.
    private const string PresentationNamespace = "HM.Presentation";

    [Fact]
    public void Domain_Should_Not_Have_Dependency_On_Other_Layers()
    {
        var assembly = typeof(Entity).Assembly;

        var otherLayers = new[]
        {
            ApplicationNamespace,
            InfrastructureNamespace,
            PresentationNamespace
        };

        // Any, not All: depending on a single one of these layers already breaks the rule.
        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(otherLayers)
            .GetResult();

        ShouldBeSuccessful(result);
    }

    [Fact]
    public void Application_Should_Not_Have_Dependency_On_Infrastructure_Or_Presentation()
    {
        var assembly = typeof(ICommandHandler<>).Assembly;

        var otherLayers = new[]
        {
            InfrastructureNamespace,
            PresentationNamespace
        };

        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(otherLayers)
            .GetResult();

        ShouldBeSuccessful(result);
    }

    [Fact]
    public void Infrastructure_Should_Not_Have_Dependency_On_Presentation()
    {
        var assembly = typeof(DependencyInjection).Assembly;

        var otherLayers = new[]
        {
            PresentationNamespace
        };

        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(otherLayers)
            .GetResult();

        ShouldBeSuccessful(result);
    }

    private static void ShouldBeSuccessful(TestResult result)
    {
        result.IsSuccessful.Should().BeTrue(
            $"these types depend on a forbidden layer: {string.Join(", ", result.FailingTypeNames ?? [])}");
    }
}
