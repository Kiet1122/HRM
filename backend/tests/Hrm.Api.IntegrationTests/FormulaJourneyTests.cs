using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hrm.Domain.Access;
using Hrm.Infrastructure.Demo;

namespace Hrm.Api.IntegrationTests;

public sealed class FormulaJourneyTests(SqlServerJourneyFactory factory) : IClassFixture<SqlServerJourneyFactory>
{
    private readonly HttpClient client=factory.CreateClient();

    [Fact]
    public async Task Hr_can_create_validate_approve_activate_and_simulate_controlled_formula()
    {
        As(ActorType.HR); var suffix=Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var component=await Send(HttpMethod.Post,"/api/hrm/v1/payroll-components",new { code=$"TEST_ALLOW_{suffix}",name="Phụ cấp kiểm thử",category="Earning",outputUnit="VND",displayOrder=99 },$"component-{suffix}");
        var componentJson=await Json(component);
        var policy=await Send(HttpMethod.Post,"/api/hrm/v1/policies",new { code=$"ALW-TEST-{suffix}",name="Allowance policy kiểm thử",policyType="Allowance",templateCode="ALW-001",effectiveFrom="2026-01-01",effectiveTo=(string?)null,changeReason="Tạo Policy cho Formula UAT",parameters=new[]{new{code="AllowanceAmount",valueJson="500000"}} },$"policy-create-{suffix}");
        var policyJson=await Json(policy); var policyVersion=policyJson.RootElement.GetProperty("policy").GetProperty("versions")[0]; var policyVersionId=policyVersion.GetProperty("id").GetGuid(); var policyRowVersion=policyVersion.GetProperty("version").GetInt64();
        var submittedPolicy=await Send(HttpMethod.Post,$"/api/hrm/v1/policies/{policyVersionId}/submit",new { reason="Gửi duyệt Policy UAT"},$"policy-submit-{suffix}",policyRowVersion); var submittedPolicyJson=await Json(submittedPolicy); policyRowVersion=submittedPolicyJson.RootElement.GetProperty("policy").GetProperty("versions")[0].GetProperty("version").GetInt64();
        var approvedPolicy=await Send(HttpMethod.Post,$"/api/hrm/v1/policies/{policyVersionId}/approve",new { reason="Duyệt Policy UAT"},$"policy-approve-{suffix}",policyRowVersion); var approvedPolicyJson=await Json(approvedPolicy); policyRowVersion=approvedPolicyJson.RootElement.GetProperty("policy").GetProperty("versions")[0].GetProperty("version").GetInt64();
        var publishedPolicy=await Send(HttpMethod.Post,$"/api/hrm/v1/policies/{policyVersionId}/publish",new { reason="Ban hành Policy UAT"},$"policy-publish-{suffix}",policyRowVersion); await Json(publishedPolicy);
        var formula=await Send(HttpMethod.Post,"/api/hrm/v1/formulas",new { code=$"TEST_FORMULA_{suffix}",name="Công thức kiểm thử",componentCode=componentJson.RootElement.GetProperty("code").GetString(),policyVersionId,ruleKey="DEFAULT",templateCode="MULTIPLY",constantValue=0.5m,primaryVariableCode="BASE_SALARY",secondaryVariableCode=(string?)null,effectiveFrom="2026-01-01",effectiveTo=(string?)null,negativePolicy="Error",operationBudget=20,changeReason="Tạo UAT",bindings=new[]{new{variableCode="BASE_SALARY",isRequired=true,defaultValueJson=(string?)null}} },$"formula-{suffix}");
        var formulaJson=await Json(formula); var formulaId=formulaJson.RootElement.GetProperty("id").GetGuid(); var formulaVersion=formulaJson.RootElement.GetProperty("versions")[0]; var versionId=formulaVersion.GetProperty("id").GetGuid(); var rowVersion=formulaVersion.GetProperty("version").GetInt64();
        var validate=await Send(HttpMethod.Post,$"/api/hrm/v1/formulas/{formulaId}/versions/{versionId}/validate",new { },$"formula-validate-{suffix}",rowVersion); rowVersion=(await Json(validate)).RootElement.GetProperty("versions")[0].GetProperty("version").GetInt64();
        var approve=await Send(HttpMethod.Post,$"/api/hrm/v1/formulas/{formulaId}/versions/{versionId}/approve",new { reason="Duyệt UAT"},$"formula-approve-{suffix}",rowVersion); rowVersion=(await Json(approve)).RootElement.GetProperty("versions")[0].GetProperty("version").GetInt64();
        var activate=await Send(HttpMethod.Post,$"/api/hrm/v1/formulas/{formulaId}/versions/{versionId}/activate",new { reason="Kích hoạt UAT"},$"formula-activate-{suffix}",rowVersion); var activated=await Json(activate); Assert.Equal("Active",activated.RootElement.GetProperty("versions")[0].GetProperty("status").GetString());
        var simulation=await client.PostAsJsonAsync($"/api/hrm/v1/formulas/{formulaId}/versions/{versionId}/simulate",new { inputs=new Dictionary<string,decimal>{{"BASE_SALARY",10_000_000m}} }); var simulationJson=await Json(simulation); Assert.Equal(5_000_000m,simulationJson.RootElement.GetProperty("value").GetDecimal());
        using var versionDetail = await client.GetAsync($"/api/hrm/v1/formulas/{formulaId}/versions/{versionId}");
        using var versionDetailJson = await Json(versionDetail);
        Assert.Equal(versionId, versionDetailJson.RootElement.GetProperty("version").GetProperty("id").GetGuid());
        Assert.Equal("BASE_SALARY", versionDetailJson.RootElement.GetProperty("bindings")[0].GetProperty("variableCode").GetString());
        using var readiness = await client.GetAsync($"/api/hrm/v1/formulas/{formulaId}/versions/{versionId}/readiness");
        using var readinessJson = await Json(readiness);
        Assert.True(readinessJson.RootElement.GetProperty("canActivate").GetBoolean());
        using var history = await client.GetAsync($"/api/hrm/v1/formulas/{formulaId}/history");
        using var historyJson = await Json(history);
        Assert.Contains(historyJson.RootElement.GetProperty("items").EnumerateArray(), item => item.GetProperty("transition").GetString() == "FormulaActivated");
    }

    private void As(ActorType actor) { client.DefaultRequestHeaders.Remove("X-Test-Subject"); client.DefaultRequestHeaders.Add("X-Test-Subject",DemoScenarioIds.Identity(actor).ToString()); }
    private async Task<HttpResponseMessage> Send(HttpMethod method,string uri,object body,string key,long? version=null) { using var request=new HttpRequestMessage(method,uri){Content=JsonContent.Create(body)}; request.Headers.Add("Idempotency-Key",key); if(version is not null) request.Headers.TryAddWithoutValidation("If-Match",$"\"{version}\""); return await client.SendAsync(request); }
    private static async Task<JsonDocument> Json(HttpResponseMessage response) { var text=await response.Content.ReadAsStringAsync(); Assert.True(response.IsSuccessStatusCode,$"{response.StatusCode}: {text}"); return JsonDocument.Parse(text); }
}
