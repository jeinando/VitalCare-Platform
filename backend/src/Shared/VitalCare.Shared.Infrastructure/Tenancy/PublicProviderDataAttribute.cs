namespace VitalCare.Shared.Infrastructure.Tenancy;

/// <summary>
/// The action shows data that a provider publishes to visitors without a session (ADR-009).
/// Never use it on an action that reads or changes personal data.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class PublicProviderDataAttribute : Attribute;
