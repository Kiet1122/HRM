using System.Net.Http.Json;
using System.Text.Json;
using Hrm.Domain.Access;
using Hrm.Infrastructure.Demo;

namespace Hrm.Api.IntegrationTests;

public sealed class CompensationJourneyTests(SqlServerJourneyFactory factory) : IClassFixture<SqlServerJourneyFactory>
{
    private readonly HttpClient client=factory.CreateClient();
    [Fact]
    public async Task Hr_can_create_validate_activate_and_resolve_compensation_profile()
    {
        As(ActorType.HR); var employee=DemoScenarioIds.Employee(ActorType.Employee); var key=Guid.NewGuid().ToString("N");
        var create=await Send(HttpMethod.Post,$"/api/hrm/v1/compensation/profiles/{employee}/versions",new{effectiveFrom="2026-08-01",effectiveTo=(string?)null,baseSalaryAmount=12000000m,employmentFraction=1m,changeReason="Khởi tạo UAT",recurringItems=Array.Empty<object>()},$"comp-create-{key}"); var created=await Json(create); var v=created.RootElement.GetProperty("versions")[0];var versionId=v.GetProperty("id").GetGuid();var row=v.GetProperty("version").GetInt64();
        var validated=await Send(HttpMethod.Post,$"/api/hrm/v1/compensation/profiles/{employee}/versions/{versionId}/validate",new{},$"comp-validate-{key}",row);row=(await Json(validated)).RootElement.GetProperty("versions")[0].GetProperty("version").GetInt64();
        var activated=await Send(HttpMethod.Post,$"/api/hrm/v1/compensation/profiles/{employee}/versions/{versionId}/activate",new{reason="Kích hoạt UAT"},$"comp-activate-{key}",row);Assert.Equal("Active",(await Json(activated)).RootElement.GetProperty("versions")[0].GetProperty("status").GetString());
        var profile=await client.GetAsync($"/api/hrm/v1/compensation/profiles/{employee}");var result=await Json(profile);Assert.Equal(12000000m,result.RootElement.GetProperty("versions")[0].GetProperty("baseSalaryAmount").GetDecimal());
        var internalOnly=await client.GetAsync($"/api/hrm/v1/compensation/profiles/{employee}/resolve?date=2026-08-09");Assert.Equal(System.Net.HttpStatusCode.Forbidden,internalOnly.StatusCode);
    }
    private void As(ActorType actor){client.DefaultRequestHeaders.Remove("X-Test-Subject");client.DefaultRequestHeaders.Add("X-Test-Subject",DemoScenarioIds.Identity(actor).ToString());}
    private async Task<HttpResponseMessage> Send(HttpMethod m,string url,object body,string key,long? version=null){using var req=new HttpRequestMessage(m,url){Content=JsonContent.Create(body)};req.Headers.Add("Idempotency-Key",key);if(version is not null)req.Headers.TryAddWithoutValidation("If-Match",$"\"{version}\"");return await client.SendAsync(req);}
    private static async Task<JsonDocument> Json(HttpResponseMessage r){var text=await r.Content.ReadAsStringAsync();Assert.True(r.IsSuccessStatusCode,$"{r.StatusCode}: {text}");return JsonDocument.Parse(text);}
}
