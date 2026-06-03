namespace CreditAI.Application.Compliance;

/// <summary>
/// Regras F5 — monitorização pós-concessão (EWI), watchlist, exportações supervisor/CIRBE.
/// </summary>
public static class CompetitiveMonitoringPolicy
{
    public const string CirbeFormatVersion = "CIRBE-STUB-1.0";
    public const string CirbeInstitutionCode = "PT-CREDITAI";
    public const string WatchlistActiveStatus = "ACTIVE";

    public const decimal DstiAlertThreshold = 0.48m;
    public const decimal OpenBankingIncomeStressThreshold = 0.5m;

    public const string AuditCirbeExportBuilt = "CIRBE_EXPORT_BUILT";
    public const string AuditSupervisorExportBuilt = "SUPERVISOR_EXPORT_BUILT";

    public static bool RequiresWatchlistEntry(IEnumerable<string> newSignalSeverities)
    {
        var list = newSignalSeverities.ToList();
        return list.Any(s => string.Equals(s, "HIGH", StringComparison.OrdinalIgnoreCase))
               || list.Count(s => string.Equals(s, "MEDIUM", StringComparison.OrdinalIgnoreCase)) >= 2;
    }

    public static bool RequiresHumanReviewEscalation(IEnumerable<string> newSignalSeverities) =>
        newSignalSeverities.Any(s => string.Equals(s, "HIGH", StringComparison.OrdinalIgnoreCase));

    public static bool OpenBankingIncomeIndicatesStress(decimal incomeStabilityIndex) =>
        incomeStabilityIndex < OpenBankingIncomeStressThreshold;
}
