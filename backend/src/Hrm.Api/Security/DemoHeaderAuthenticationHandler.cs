using System.Security.Claims;
using System.Text.Encodings.Web;
using Hrm.Domain.Access;
using Hrm.Infrastructure.Demo;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Hrm.Api.Security;

public sealed class DemoHeaderAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "DemoHeader";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Demo-Actor", out var rawActor)
            || !Enum.TryParse<ActorType>(rawActor, true, out var actor))
            return Task.FromResult(AuthenticateResult.NoResult());
        Request.Headers.TryGetValue("X-Demo-Account", out var account);
        if (!string.IsNullOrWhiteSpace(account) && account.ToString() != "account-multi")
            actor = DemoScenarioIds.ActorForAccount(account.ToString());

        // The development header may select the manager scenario, but it must
        // still resolve to the single DB-backed identity of that employee.
        var identityId = DemoScenarioIds.Identity(actor);
        var identity = new ClaimsIdentity(
            [
                new Claim(
                    ClaimTypes.NameIdentifier,
                    identityId.ToString())
            ],
            SchemeName);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
