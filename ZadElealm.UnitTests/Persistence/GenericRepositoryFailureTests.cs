using Microsoft.EntityFrameworkCore;
using Xunit;
using ZadElealm.Core.Models;
using ZadElealm.Core.Specifications;
using ZadElealm.Repository.Data.Datbases;
using ZadElealm.Repository.Repositories;

namespace ZadElealm.UnitTests.Persistence;

/// <summary>
/// Pins how a failed read surfaces: callers, including the dashboard, show or log this message.
/// </summary>
public sealed class GenericRepositoryFailureTests
{
    public static TheoryData<string, string, Func<GenericRepository<Category>, Task>> WrappedReads => new()
    {
        { "GetEntity", "Couldn't retrieve entity with id: ", repository => repository.GetEntityAsync(1) },
        { "GetEntityNoTracking", "Couldn't retrieve entity with id: ", repository => repository.GetEntityWithNoTrackingAsync(1) },
        { "GetAll", "Couldn't retrieve entities: ", repository => repository.GetAllAsync() },
        { "GetAllNoTracking", "Couldn't retrieve entities: ", repository => repository.GetAllWithNoTrackingAsync() },
        { "GetEntityWithSpec", "Couldn't retrieve entity with specification: ", repository => repository.GetEntityWithSpecAsync(AnySpecification()) },
        { "GetEntityWithSpecNoTracking", "Couldn't retrieve entity with specification: ", repository => repository.GetEntityWithSpecNoTrackingAsync(AnySpecification()) },
        { "GetAllWithSpec", "Couldn't retrieve entities with specification: ", repository => repository.GetAllWithSpecAsync(AnySpecification()) },
        { "GetAllWithSpecNoTracking", "Couldn't retrieve entities with specification: ", repository => repository.GetAllWithSpecNoTrackingAsync(AnySpecification()) }
    };

    [Theory]
    [MemberData(nameof(WrappedReads))]
    public async Task FailedRead_IsRethrownWithItsContext(
        string read,
        string expectedPrefix,
        Func<GenericRepository<Category>, Task> act)
    {
        Assert.NotEmpty(read);

        var exception = await Assert.ThrowsAsync<Exception>(() => act(CreateBrokenRepository()));

        Assert.StartsWith(expectedPrefix, exception.Message);
        Assert.True(exception.Message.Length > expectedPrefix.Length);
        Assert.IsType<ObjectDisposedException>(exception.InnerException);
    }

    [Fact]
    public async Task CountAndAdd_LetTheOriginalFailureThrough()
    {
        var repository = CreateBrokenRepository();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => repository.CountAsync(AnySpecification()));
        await Assert.ThrowsAsync<ObjectDisposedException>(() => repository.AddAsync(new Category()));
    }

    [Fact]
    public async Task ACancelledRead_IsNotReportedAsAFailure()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await using var context = CreateContext();
        var repository = new GenericRepository<Category>(context);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => repository.GetAllWithNoTrackingAsync(cancellation.Token));
    }

    private static ISpecification<Category> AnySpecification()
        => new BaseSpecification<Category>(category => category.Id == 1);

    private static GenericRepository<Category> CreateBrokenRepository()
    {
        var context = CreateContext();
        context.Dispose();
        return new GenericRepository<Category>(context);
    }

    private static AppDbContext CreateContext()
        => new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"repository-{Guid.NewGuid()}")
            .Options);
}
