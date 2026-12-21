namespace VitalCare.Shared.Kernel.Auditing;

/// <summary>
/// Marks an entity whose changes and reads go to the audit log: patient and payment data (ADR-010).
/// Changes are recorded automatically when they are saved; reads are recorded with <see cref="IAuditLog"/>.
/// </summary>
public interface IAudited
{
    Guid Id { get; }
}
