using CreditAI.API.Controllers;
using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.IntegrationTests;

public sealed class ModelRegistryControllerTests
{
    [Fact]
    public async Task Approve_WhenServiceSignalsNotFound_ShouldReturn404()
    {
        var controller = CreateController(new StubModelRegistryService
        {
            ApproveException = new InvalidOperationException("Modelo nao encontrado no registry.")
        });

        var response = await controller.Approve(
            new ApproveModelRequest(Guid.NewGuid(), "supervisor@creditai.local", "ok"),
            CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status404NotFound, notFound.StatusCode);
    }

    [Fact]
    public async Task Approve_WhenMrmGateFails_ShouldReturn400()
    {
        var controller = CreateController(new StubModelRegistryService
        {
            ApproveException = new InvalidOperationException("Gate MRM: backtesting com resultado PASS obrigatorio antes de aprovar.")
        });

        var response = await controller.Approve(
            new ApproveModelRequest(Guid.NewGuid(), "supervisor@creditai.local", "ok"),
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);
    }

    [Fact]
    public async Task RegisterDraft_WhenServiceSignalsValidationError_ShouldReturn400()
    {
        var controller = CreateController(new StubModelRegistryService
        {
            RegisterException = new InvalidOperationException("ModelVersion e obrigatorio.")
        });

        var response = await controller.RegisterDraft(
            new RegisterModelDraftRequest(
                ApplicantSegment.Consumer,
                string.Empty,
                "teste",
                "modelrisk@creditai.local",
                "https://cards/test",
                ModelRegistryTestHelper.CompliantMetrics,
                true,
                "validator@creditai.local"),
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);
    }

    private static ModelsController CreateController(StubModelRegistryService registry) =>
        new(registry, new StubModelDriftMonitor(), new StubModelBacktesting());

    private sealed class StubModelRegistryService : IModelRegistryService
    {
        public Exception? RegisterException { get; set; }
        public Exception? ApproveException { get; set; }

        public Task<IReadOnlyList<ModelRegistryEntryDto>> GetEntriesAsync(ApplicantSegment? segment, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ModelRegistryEntryDto>>([]);

        public Task<ModelRegistryEntryDto> RegisterDraftAsync(RegisterModelDraftCommand command, CancellationToken ct)
        {
            if (RegisterException is not null) throw RegisterException;
            return Task.FromResult(new ModelRegistryEntryDto(
                Guid.NewGuid(),
                command.Segment,
                command.ModelVersion,
                "DRAFT",
                command.ValidationSummary,
                null,
                command.CreatedBy,
                DateTimeOffset.UtcNow,
                null,
                null,
                command.ModelCardUri,
                command.Metrics,
                command.FairnessPassed,
                command.IndependentValidatedBy));
        }

        public Task<ModelRegistryEntryDto> ApproveAsync(ApproveModelCommand command, CancellationToken ct)
        {
            if (ApproveException is not null) throw ApproveException;
            return Task.FromResult(new ModelRegistryEntryDto(
                command.ModelId,
                ApplicantSegment.Consumer,
                "consumer-v1.1.0",
                "APPROVED",
                "ok",
                command.ApprovalNotes,
                "modelrisk@creditai.local",
                DateTimeOffset.UtcNow,
                command.ApprovedBy,
                DateTimeOffset.UtcNow,
                "https://cards/test",
                ModelRegistryTestHelper.CompliantMetrics,
                true,
                "validator@creditai.local"));
        }

        public Task<ModelRegistryEntryDto?> GetCurrentApprovedAsync(ApplicantSegment segment, CancellationToken ct) =>
            Task.FromResult<ModelRegistryEntryDto?>(null);
    }

    private sealed class StubModelDriftMonitor : IModelDriftMonitor
    {
        public Task<ModelDriftEvaluationResult> RecordAndEvaluateAsync(ModelDriftEvaluationCommand command, CancellationToken ct) =>
            Task.FromResult(new ModelDriftEvaluationResult(0, 0, false, false, false, new Dictionary<string, double>()));

        public Task<IReadOnlyList<ModelDriftAlertDto>> GetAlertsAsync(ApplicantSegment? segment, int take, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ModelDriftAlertDto>>([]);
    }

    private sealed class StubModelBacktesting : IModelBacktestingService
    {
        public Task<ModelBacktestReportDto> RunBacktestAsync(RunModelBacktestCommand command, CancellationToken ct) =>
            Task.FromResult(new ModelBacktestReportDto(
                Guid.NewGuid(), command.ModelRegistryId, "v1", "CONSUMER", 0.8, 0.6, 0.1, 0.1, 0.09, true, command.RunBy, DateTimeOffset.UtcNow));

        public Task<IReadOnlyList<ModelBacktestReportDto>> GetReportsAsync(Guid? modelRegistryId, int take, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ModelBacktestReportDto>>([]);

        public Task<ModelBacktestReportDto?> GetLatestPassingReportAsync(string segment, string modelVersion, CancellationToken ct) =>
            Task.FromResult<ModelBacktestReportDto?>(null);
    }
}
