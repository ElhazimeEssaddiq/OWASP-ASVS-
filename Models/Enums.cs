namespace SecurityNorms.Models;

public enum AuditSessionStatus
{
    InProgress,
    Completed
}

public enum AuditResultStatus
{
    Unknown,
    Valid,
    NotValid,
    NotApplicable
}
