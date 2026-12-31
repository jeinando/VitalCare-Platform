using Microsoft.AspNetCore.Http;
using VitalCare.Shared.Infrastructure.Tenancy;

namespace VitalCare.Shared.Infrastructure.IntegrationTests;

public sealed class RequestTenantContextTests
{
    [Fact]
    public void An_action_marked_as_public_provider_data_has_the_public_provider() =>
        ProviderFor(new DefaultHttpContext(), new PublicProviderDataAttribute())
            .ShouldBe(RequestTenantContext.PublicProviderId);

    [Fact]
    public void Any_other_action_has_no_provider() =>
        ProviderFor(new DefaultHttpContext()).ShouldBeNull();

    [Fact]
    public void Without_a_request_there_is_no_provider() =>
        new RequestTenantContext(new HttpContextAccessor { HttpContext = null }).ProviderId.ShouldBeNull();

    private static Guid? ProviderFor(HttpContext context, params object[] metadata)
    {
        context.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(metadata), "test"));
        return new RequestTenantContext(new HttpContextAccessor { HttpContext = context }).ProviderId;
    }
}
