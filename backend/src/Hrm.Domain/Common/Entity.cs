namespace Hrm.Domain.Common;

public abstract class Entity
{
    public Guid Id { get; protected set; }
}

public abstract class VersionedEntity : Entity
{
    public long Version { get; protected set; } = 1;

    protected void Touch() => Version++;

    public void IncrementVersion() => Touch();
}

public sealed class DomainRuleException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
