namespace RazorSchool.Web.Services.Lifetimes;

// The classic service-lifetime demo. One class, registered three times with three lifetimes:
//   services.AddTransient<ITransientOperation, Operation>();  -> new object every time it is asked for
//   services.AddScoped<IScopedOperation, Operation>();        -> one object per HTTP request
//   services.AddSingleton<ISingletonOperation, Operation>();  -> one object for the whole application
// Comparing the ids on the Dependency Injection page shows the difference.

public interface IOperation
{
    /// <summary>Short random id, created when the object is constructed.</summary>
    string OperationId { get; }
}

public interface ITransientOperation : IOperation;

public interface IScopedOperation : IOperation;

public interface ISingletonOperation : IOperation;

public sealed class Operation : ITransientOperation, IScopedOperation, ISingletonOperation
{
    public string OperationId { get; } = Guid.NewGuid().ToString("N")[..8];
}

/// <summary>
/// A second consumer of the same three services. Because it is itself scoped,
/// it receives the same scoped instance as the page, but a different transient one.
/// </summary>
public sealed class OperationReporter(
    ITransientOperation transient,
    IScopedOperation scoped,
    ISingletonOperation singleton)
{
    public ITransientOperation Transient { get; } = transient;

    public IScopedOperation Scoped { get; } = scoped;

    public ISingletonOperation Singleton { get; } = singleton;
}
