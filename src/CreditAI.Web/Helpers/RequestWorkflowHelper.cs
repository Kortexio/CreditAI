using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.Web.Helpers;

public static class RequestWorkflowHelper
{
    private static readonly Dictionary<string, int> StepPercents = new(StringComparer.OrdinalIgnoreCase)
    {
        ["INTAKE"] = 10,
        ["AML"] = 25,
        ["COLLECT"] = 45,
        ["FEATURES"] = 55,
        ["SCORE"] = 65,
        ["SOLVENCY"] = 75,
        ["PROPOSAL"] = 85,
        ["NARRATIVE"] = 92,
        ["PACKAGE"] = 98
    };

    public static int ComputeProgress(CreditRequestStatus status, IReadOnlyList<PipelineStepDto> steps)
    {
        if (status == CreditRequestStatus.Decided)
            return 100;

        if (steps.Count > 0)
        {
            var last = steps[^1].Step;
            if (StepPercents.TryGetValue(last, out var percent))
                return percent;
        }

        return status switch
        {
            CreditRequestStatus.Intake => 5,
            CreditRequestStatus.KycInProgress => 15,
            CreditRequestStatus.AwaitingManualData => 40,
            CreditRequestStatus.Scored => 70,
            CreditRequestStatus.HumanReview => 90,
            _ => 0
        };
    }

    public static string ProgressLabel(CreditRequestStatus status, IReadOnlyList<PipelineStepDto> steps)
    {
        if (status == CreditRequestStatus.Decided)
            return "Concluído";

        if (steps.Count > 0)
            return steps[^1].Step;

        return status switch
        {
            CreditRequestStatus.Intake => "Intake",
            CreditRequestStatus.KycInProgress => "Em processamento",
            CreditRequestStatus.AwaitingManualData => "Aguarda dados manuais",
            CreditRequestStatus.Scored => "Scoring concluído",
            CreditRequestStatus.HumanReview => "Revisão humana",
            _ => "A iniciar"
        };
    }

    public static string StatusBadgeClass(CreditRequestStatus status) => status switch
    {
        CreditRequestStatus.Decided => "bg-success",
        CreditRequestStatus.HumanReview => "bg-primary",
        CreditRequestStatus.Scored => "bg-info text-dark",
        CreditRequestStatus.AwaitingManualData => "bg-warning text-dark",
        CreditRequestStatus.KycInProgress => "bg-secondary",
        _ => "bg-light text-dark"
    };

    public static string StatusLabel(CreditRequestStatus status) => status switch
    {
        CreditRequestStatus.Intake => "Intake",
        CreditRequestStatus.KycInProgress => "Em processamento",
        CreditRequestStatus.AwaitingManualData => "Aguarda dados manuais",
        CreditRequestStatus.Scored => "Scored",
        CreditRequestStatus.HumanReview => "Revisão humana",
        CreditRequestStatus.Decided => "Decidido",
        _ => status.ToString()
    };

    public static string? NextActionMessage(CreditRequestStatus status, ManualDataEntryFormDto? manualForm)
    {
        return status switch
        {
            CreditRequestStatus.AwaitingManualData => BuildManualDataMessage(manualForm),
            CreditRequestStatus.HumanReview => "Pedido na fila de revisão humana — analise a proposta e registe a decisão.",
            CreditRequestStatus.Scored when manualForm is not null => "Scoring concluído — envie para revisão humana ou finalize a decisão.",
            CreditRequestStatus.Decided => "Processo concluído. Consulte score, proposta e explicação abaixo.",
            CreditRequestStatus.KycInProgress => "Pipeline em execução ou aguarda conclusão das integrações.",
            _ => null
        };
    }

    public static bool SourceNeedsAttention(ManualDataSourceFormDto source) =>
        !source.Submitted && !string.Equals(source.OutcomeReason, "Ok", StringComparison.OrdinalIgnoreCase);

    public static bool AllManualGapsResolved(ManualDataEntryFormDto? form) =>
        form is not null && form.Sources.All(s => s.Submitted || string.Equals(s.OutcomeReason, "Ok", StringComparison.OrdinalIgnoreCase));

    public static int PendingSourceCount(ManualDataEntryFormDto? form) =>
        form?.Sources.Count(SourceNeedsAttention) ?? 0;

    private static string BuildManualDataMessage(ManualDataEntryFormDto? form)
    {
        var pending = PendingSourceCount(form);
        if (pending == 0)
            return "Todas as fontes estão preenchidas — clique em «Retomar pipeline» para continuar.";

        return $"Faltam {pending} fonte(s) de dados — preencha manualmente ou envie documentos (OCR).";
    }
}
