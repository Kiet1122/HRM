using Hrm.Domain.Common;

namespace Hrm.Domain.Reporting;

public sealed class MetricDefinition : VersionedEntity
{
    private MetricDefinition() { }
    public MetricDefinition(Guid id,string code,int definitionVersion,string name,string sourceOwner,string grain,string unit,string sensitivity,int minimumCohort,string calculationSpec,string status,string checksum)
    {Id=id;Code=code;DefinitionVersion=definitionVersion;Name=name;SourceOwner=sourceOwner;Grain=grain;Unit=unit;Sensitivity=sensitivity;MinimumCohort=minimumCohort;CalculationSpec=calculationSpec;Status=status;Checksum=checksum;}
    public string Code{get;private set;}=string.Empty;public int DefinitionVersion{get;private set;}public string Name{get;private set;}=string.Empty;public string SourceOwner{get;private set;}=string.Empty;public string Grain{get;private set;}=string.Empty;public string Unit{get;private set;}=string.Empty;public string Sensitivity{get;private set;}=string.Empty;public int MinimumCohort{get;private set;}public string CalculationSpec{get;private set;}=string.Empty;public string Status{get;private set;}="Published";public string Checksum{get;private set;}=string.Empty;
}

public sealed class ReportDefinition : VersionedEntity
{
    private ReportDefinition() { }
    public ReportDefinition(Guid id,string code,int definitionVersion,string name,string sourceOwner,string columnsJson,string filtersJson,string requiredPermission,string sensitivity,int exportLimit,string status,string checksum)
    {Id=id;Code=code;DefinitionVersion=definitionVersion;Name=name;SourceOwner=sourceOwner;ColumnsJson=columnsJson;FiltersJson=filtersJson;RequiredPermission=requiredPermission;Sensitivity=sensitivity;ExportLimit=exportLimit;Status=status;Checksum=checksum;}
    public string Code{get;private set;}=string.Empty;public int DefinitionVersion{get;private set;}public string Name{get;private set;}=string.Empty;public string SourceOwner{get;private set;}=string.Empty;public string ColumnsJson{get;private set;}="[]";public string FiltersJson{get;private set;}="{}";public string RequiredPermission{get;private set;}=string.Empty;public string Sensitivity{get;private set;}=string.Empty;public int ExportLimit{get;private set;}public string Status{get;private set;}="Published";public string Checksum{get;private set;}=string.Empty;
}

public sealed class ReportRun : VersionedEntity
{
    private ReportRun() { }
    public ReportRun(Guid id, Guid reportDefinitionId, Guid requesterIdentityId, long accessContextRevision, string scope, string filtersJson, string filterHash, DateTimeOffset sourceAsOf, int rowCount, string resultJson)
    {
        Id = id; ReportDefinitionId = reportDefinitionId; RequesterIdentityId = requesterIdentityId;
        AccessContextRevision = accessContextRevision; Scope = scope; FiltersJson = filtersJson;
        FilterHash = filterHash; SourceAsOf = sourceAsOf; RowCount = rowCount; ResultJson = resultJson;
        Status = "Completed"; StartedAtUtc = sourceAsOf; CompletedAtUtc = sourceAsOf; Version = 1;
    }
    public Guid ReportDefinitionId { get; private set; }
    public Guid RequesterIdentityId { get; private set; }
    public long AccessContextRevision { get; private set; }
    public string Scope { get; private set; } = string.Empty;
    public string FiltersJson { get; private set; } = "{}";
    public string FilterHash { get; private set; } = string.Empty;
    public string Status { get; private set; } = "Completed";
    public int RowCount { get; private set; }
    public string ResultJson { get; private set; } = "[]";
    public DateTimeOffset SourceAsOf { get; private set; }
    public DateTimeOffset StartedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
}

public sealed class ReportExportFile : VersionedEntity
{
    private ReportExportFile() { }
    public ReportExportFile(Guid id, Guid reportRunId, Guid requesterIdentityId, string format, string fileName, byte[] content, string checksum, DateTimeOffset createdAtUtc)
    {
        Id = id; ReportRunId = reportRunId; RequesterIdentityId = requesterIdentityId;
        Format = format; FileName = fileName; Content = content; Checksum = checksum;
        CreatedAtUtc = createdAtUtc; ExpiresAtUtc = createdAtUtc.AddHours(24); Version = 1;
    }
    public Guid ReportRunId { get; private set; }
    public Guid RequesterIdentityId { get; private set; }
    public string Format { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public byte[] Content { get; private set; } = [];
    public string Checksum { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public int DownloadCount { get; private set; }
    public DateTimeOffset? DownloadedAtUtc { get; private set; }
    public void MarkDownloaded(DateTimeOffset atUtc)
    {
        if (atUtc > ExpiresAtUtc) throw new InvalidOperationException("REPORT_FILE_EXPIRED");
        if (DownloadCount > 0) throw new InvalidOperationException("REPORT_FILE_ALREADY_DOWNLOADED");
        DownloadCount = 1; DownloadedAtUtc = atUtc; Version++;
    }
}
