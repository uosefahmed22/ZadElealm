using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ZadElealm.IntegrationTests;

/// <summary>
/// Pins the public API surface: verb, route, authorization, inputs and declared response type.
/// A deliberate change must update <c>ApiContract.approved.txt</c> in the same commit.
/// </summary>
public sealed class ApiContractTests : IClassFixture<ZadElealmApiFactory>
{
    private readonly ZadElealmApiFactory _factory;

    public ApiContractTests(ZadElealmApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task PublicEndpoints_MatchTheApprovedContract()
    {
        var approvedPath = Path.Combine(AppContext.BaseDirectory, "ApiContract.approved.txt");
        var approved = (await File.ReadAllLinesAsync(approvedPath))
            .Where(line => line.Length > 0)
            .ToArray();

        var actual = DescribeEndpoints();
        await File.WriteAllLinesAsync(
            Path.Combine(AppContext.BaseDirectory, "ApiContract.received.txt"),
            actual);

        Assert.Equal(approved, actual);
    }

    private string[] DescribeEndpoints()
        => _factory.Services
            .GetRequiredService<IActionDescriptorCollectionProvider>()
            .ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Select(Describe)
            .Order(StringComparer.Ordinal)
            .ToArray();

    private static string Describe(ControllerActionDescriptor action)
    {
        var verbs = action.EndpointMetadata
            .OfType<HttpMethodAttribute>()
            .SelectMany(attribute => attribute.HttpMethods)
            .Distinct()
            .Order(StringComparer.Ordinal);
        var authorization = action.EndpointMetadata
            .OfType<IAuthorizeData>()
            .Select(data => $"{data.AuthenticationSchemes}:{data.Roles ?? "*"}")
            .Distinct()
            .Order(StringComparer.Ordinal);
        var inputs = action.Parameters
            .Where(parameter => parameter.ParameterType != typeof(CancellationToken))
            .Select(parameter =>
                $"{FormatType(parameter.ParameterType)} {parameter.Name} from {parameter.BindingInfo?.BindingSource?.Id ?? BindingSource.ModelBinding.Id}");

        return string.Join(" | ",
            string.Join(',', verbs),
            action.AttributeRouteInfo?.Template,
            $"auth[{string.Join(',', authorization)}]",
            $"in[{string.Join(", ", inputs)}]",
            FormatType(action.MethodInfo.ReturnType));
    }

    private static string FormatType(Type type)
        => type.IsGenericType
            ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(',', type.GetGenericArguments().Select(FormatType))}>"
            : type.Name;
}
