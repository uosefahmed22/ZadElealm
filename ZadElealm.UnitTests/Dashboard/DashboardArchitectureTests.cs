using AdminDashboard.Controllers;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Xunit;
using ZadElealm.Repository.Data.Datbases;

namespace ZadElealm.UnitTests.Dashboard;

/// <summary>Keeps the rules every dashboard feature follows. See AdminDashboard/README.md.</summary>
public sealed class DashboardArchitectureTests
{
    // The project reference stays because it hosts the API endpoints; the dashboard code must not lean on its types.
    [Fact]
    public void Dashboard_DoesNotUseApiProjectTypes()
        => Assert.DoesNotContain(
            typeof(HomeController).Assembly.GetReferencedAssemblies(),
            assembly => assembly.Name == "ZadElealm.Apis");

    [Fact]
    public void Controllers_OnlySendRequestsAndUseDashboardServices()
        => Assert.Empty(
            from controller in Types.Where(type => typeof(Controller).IsAssignableFrom(type))
            from dependency in Dependencies(controller)
            where dependency != typeof(IMediator)
                  && dependency.Namespace != "AdminDashboard.Services"
                  && !typeof(ILogger).IsAssignableFrom(dependency)
            select $"{controller.Name} depends on {dependency.Name}");

    // Read screens may project straight from the DbContext. Everything that saves goes through IUnitOfWork.
    [Fact]
    public void DbContext_IsUsedByQueryHandlersOnly()
        => Assert.Empty(
            Types.Where(type => Dependencies(type).Contains(typeof(AppDbContext)) && !type.Name.EndsWith("QueryHandler"))
                .Select(type => type.Name));

    [Fact]
    public void Requests_LiveInTheFolderAndCarryTheNameOfTheirKind()
        => Assert.Empty(
            Types.Where(type => typeof(IBaseRequest).IsAssignableFrom(type))
                .Where(type => !(type.Name.EndsWith("Query") && type.Namespace!.StartsWith("AdminDashboard.Queries."))
                               && !(type.Name.EndsWith("Command") && type.Namespace!.StartsWith("AdminDashboard.Commands.")))
                .Select(type => type.FullName));

    [Fact]
    public void Queries_ReturnDashboardModelsInsteadOfEntities()
        => Assert.Empty(
            from query in Types.Where(type => type.Name.EndsWith("Query"))
            from request in query.GetInterfaces().Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IRequest<>))
            let response = request.GetGenericArguments()[0]
            let model = response.IsGenericType ? response.GetGenericArguments()[0] : response
            where model.Assembly != typeof(HomeController).Assembly
            select $"{query.Name} returns {model.Name}");

    private static IEnumerable<Type> Types
        => typeof(HomeController).Assembly.GetTypes().Where(type => type is { IsClass: true, IsAbstract: false });

    private static IEnumerable<Type> Dependencies(Type type)
        => type.GetConstructors().SelectMany(constructor => constructor.GetParameters()).Select(parameter => parameter.ParameterType);
}
