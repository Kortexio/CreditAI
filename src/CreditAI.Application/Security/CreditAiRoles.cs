namespace CreditAI.Application.Security;

/// <summary>
/// RBAC roles aligned with segregation of duties (architecture docs).
/// </summary>
public static class CreditAiRoles
{
    public const string Analyst = "Analyst";
    public const string Supervisor = "Supervisor";
    public const string Auditor = "Auditor";
    public const string RiskValidator = "RiskValidator";
    public const string AmlOfficer = "AmlOfficer";
    public const string Admin = "Admin";

    public static readonly IReadOnlyDictionary<string, string> EntraAppRoleAliases =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["ROLE_ANALYST"] = Analyst,
            ["ROLE_RISK_VALIDATOR"] = RiskValidator,
            ["ROLE_AML_OFFICER"] = AmlOfficer,
            ["ROLE_AUDITOR"] = Auditor,
            ["ROLE_ADMIN"] = Admin,
            ["ROLE_SUPERVISOR"] = Supervisor
        };
}
