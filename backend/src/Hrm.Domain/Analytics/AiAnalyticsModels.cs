using Hrm.Domain.Common;

namespace Hrm.Domain.Analytics;

public sealed class AiUseCaseDefinition : VersionedEntity
{
    private AiUseCaseDefinition() { }
    public AiUseCaseDefinition(Guid id,string code,int definitionVersion,string purpose,string modelClass,int minimumCohort,string status,string checksum){Id=id;Code=code;DefinitionVersion=definitionVersion;Purpose=purpose;ModelClass=modelClass;MinimumCohort=minimumCohort;Status=status;Checksum=checksum;Version=1;}
    public string Code{get;private set;}=string.Empty; public int DefinitionVersion{get;private set;} public string Purpose{get;private set;}=string.Empty; public string ModelClass{get;private set;}=string.Empty; public int MinimumCohort{get;private set;} public string Status{get;private set;}="Approved"; public string Checksum{get;private set;}=string.Empty;
    public void Suspend(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainRuleException("AI_SUSPEND_REASON_REQUIRED", "Phải có lý do khi tạm ngưng use case AI.");
        if (Status == "Suspended") throw new DomainRuleException("AI_USE_CASE_ALREADY_SUSPENDED", "Use case AI đã bị tạm ngưng.");
        Status = "Suspended";
        Touch();
    }
}

public sealed class AiModelVersion : VersionedEntity
{
    private AiModelVersion() { }
    public AiModelVersion(Guid id,string code,int modelVersion,string modelClass,string featureSchemaVersion,decimal threshold,decimal contamination,string evalDatasetVersion,string evalMetricsJson,string status,string artifactHash){Id=id;Code=code;ModelVersion=modelVersion;ModelClass=modelClass;FeatureSchemaVersion=featureSchemaVersion;Threshold=threshold;Contamination=contamination;EvalDatasetVersion=evalDatasetVersion;EvalMetricsJson=evalMetricsJson;Status=status;ArtifactHash=artifactHash;Version=1;}
    public string Code{get;private set;}=string.Empty;public int ModelVersion{get;private set;}public string ModelClass{get;private set;}=string.Empty;public string FeatureSchemaVersion{get;private set;}=string.Empty;public decimal Threshold{get;private set;}public decimal Contamination{get;private set;}public string EvalDatasetVersion{get;private set;}=string.Empty;public string EvalMetricsJson{get;private set;}="{}";public string Status{get;private set;}="Active";public string ArtifactHash{get;private set;}=string.Empty;
    public void Activate()
    {
        if (Status == "Active") throw new DomainRuleException("AI_MODEL_ALREADY_ACTIVE", "Model AI đã ở trạng thái hoạt động.");
        Status = "Active";
        Touch();
    }

    public void Suspend(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new DomainRuleException("AI_SUSPEND_REASON_REQUIRED", "Phải có lý do khi tạm ngưng model AI.");
        if (Status == "Suspended") throw new DomainRuleException("AI_MODEL_ALREADY_SUSPENDED", "Model AI đã bị tạm ngưng.");
        Status = "Suspended";
        Touch();
    }
}

public sealed class AiAnalysisRun : VersionedEntity
{
    private AiAnalysisRun() { }
    public AiAnalysisRun(Guid id,Guid useCaseId,Guid modelVersionId,Guid requesterIdentityId,long accessContextRevision,string scope,DateOnly from,DateOnly to,string inputSnapshotHash,string sourceWatermarksJson,DateTimeOffset now){Id=id;UseCaseId=useCaseId;ModelVersionId=modelVersionId;RequesterIdentityId=requesterIdentityId;AccessContextRevision=accessContextRevision;Scope=scope;From=from;To=to;InputSnapshotHash=inputSnapshotHash;SourceWatermarksJson=sourceWatermarksJson;Status="Completed";StartedAtUtc=now;CompletedAtUtc=now;Version=1;}
    public Guid UseCaseId{get;private set;}public Guid ModelVersionId{get;private set;}public Guid RequesterIdentityId{get;private set;}public long AccessContextRevision{get;private set;}public string Scope{get;private set;}=string.Empty;public DateOnly From{get;private set;}public DateOnly To{get;private set;}public string InputSnapshotHash{get;private set;}=string.Empty;public string SourceWatermarksJson{get;private set;}="{}";public string Status{get;private set;}="Completed";public DateTimeOffset StartedAtUtc{get;private set;}public DateTimeOffset? CompletedAtUtc{get;private set;}public string? FailureCode{get;private set;}
}

public sealed class AiInsight : VersionedEntity
{
    private AiInsight() { }
    public AiInsight(Guid id,Guid runId,Guid? employeeId,string category,string summary,string evidenceJson,decimal score,decimal confidence,string limitations,DateTimeOffset asOf,string reviewStatus="New")
    {
        if (reviewStatus is not ("New" or "Reviewed" or "AcceptedAsLead" or "Dismissed"))
            throw new DomainRuleException("AI_REVIEW_INVALID", "Trạng thái review không hợp lệ.");
        Id=id;RunId=runId;EmployeeId=employeeId;Category=category;Summary=summary;EvidenceJson=evidenceJson;Score=score;Confidence=confidence;Limitations=limitations;AsOf=asOf;ReviewStatus=reviewStatus;ExpiresAtUtc=asOf.AddDays(90);Version=1;
    }
    public Guid RunId{get;private set;}public Guid? EmployeeId{get;private set;}public string Category{get;private set;}=string.Empty;public string Summary{get;private set;}=string.Empty;public string EvidenceJson{get;private set;}="[]";public decimal Score{get;private set;}public decimal Confidence{get;private set;}public string Limitations{get;private set;}=string.Empty;public DateTimeOffset AsOf{get;private set;}public string ReviewStatus{get;private set;}="New";public DateTimeOffset ExpiresAtUtc{get;private set;}
    public void Review(string outcome){if(outcome is not ("Reviewed" or "AcceptedAsLead" or "Dismissed"))throw new DomainRuleException("AI_REVIEW_INVALID","Kết quả review không hợp lệ.");ReviewStatus=outcome;Touch();}
}

public sealed class AiReviewFeedback : Entity
{
    private AiReviewFeedback() { }
    public AiReviewFeedback(Guid id,Guid insightId,Guid reviewerIdentityId,string outcome,string reasonCode,DateTimeOffset atUtc){Id=id;InsightId=insightId;ReviewerIdentityId=reviewerIdentityId;Outcome=outcome;ReasonCode=reasonCode;ReviewedAtUtc=atUtc;}
    public Guid InsightId{get;private set;}public Guid ReviewerIdentityId{get;private set;}public string Outcome{get;private set;}=string.Empty;public string ReasonCode{get;private set;}=string.Empty;public DateTimeOffset ReviewedAtUtc{get;private set;}
}
