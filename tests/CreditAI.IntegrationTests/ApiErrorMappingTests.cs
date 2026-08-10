using CreditAI.API.Controllers;
using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CreditAI.IntegrationTests;

public sealed class ApiErrorMappingTests
{
    [Fact]
    public async Task CreditDecision_Get_WhenAmlSanctionsBlock_ShouldReturn403()
    {
        var controller = new CreditDecisionController(new StubDecisionPipeline
        {
            Exception = new InvalidOperationException("Match positivo de sanções; pipeline bloqueado e caso AML aberto.")
        });

        var response = await controller.GetByRequestId(Guid.NewGuid(), CancellationToken.None);

        var forbidden = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public async Task CreditDecision_Get_WhenCrcUnavailable_ShouldReturn503()
    {
        var controller = new CreditDecisionController(new StubDecisionPipeline
        {
            Exception = new InvalidOperationException("Fonte regulatória CRC indisponível; pedido escalado para revisão humana.")
        });

        var response = await controller.GetByRequestId(Guid.NewGuid(), CancellationToken.None);

        var unavailable = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, unavailable.StatusCode);
    }

    [Fact]
    public async Task CreditDecision_Get_WhenPipelineSignalsNotFound_ShouldReturn404()
    {
        var controller = new CreditDecisionController(new StubDecisionPipeline
        {
            Exception = new InvalidOperationException("Pedido de crédito não encontrado.")
        });

        var response = await controller.GetByRequestId(Guid.NewGuid(), CancellationToken.None);

        var notFound = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status404NotFound, notFound.StatusCode);
    }

    [Fact]
    public async Task CreditRequests_Post_WithInvalidAmount_ShouldReturn400()
    {
        var controller = new CreditRequestsController(new StubIntakeService());

        var response = await controller.Create(
            new CreateCreditRequestRequest(
                Guid.NewGuid(),
                ApplicantType.Natural,
                ApplicantSegment.Consumer,
                0,
                48,
                "teste",
                new CreditRequestConsents(true, true)),
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);
    }

    [Fact]
    public async Task HumanReview_Enqueue_WhenServiceSignalsNotFound_ShouldReturn404()
    {
        var controller = new HumanReviewController(new StubHumanReviewService
        {
            EnqueueException = new InvalidOperationException("RequestId não encontrado.")
        });

        var response = await controller.Enqueue(
            new EnqueueHumanReviewRequestCommand(Guid.NewGuid(), "analyst@creditai.local"),
            CancellationToken.None);

        var notFound = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status404NotFound, notFound.StatusCode);
    }

    [Fact]
    public async Task HumanReview_RegisterDecision_WhenServiceSignalsConcurrency_ShouldReturn409()
    {
        var controller = new HumanReviewController(new StubHumanReviewService
        {
            RegisterDecisionException = new InvalidOperationException("Conflito concorrente ao registar decisão de revisão humana.")
        });

        var response = await controller.RegisterDecision(
            new RegisterHumanReviewDecisionCommand(Guid.NewGuid(), "analyst@creditai.local", "APPROVED", "teste", 1000, false),
            CancellationToken.None);

        var conflict = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
    }

    [Fact]
    public async Task HumanReview_RegisterDecision_WhenServiceSignalsNotFound_ShouldReturn404()
    {
        var controller = new HumanReviewController(new StubHumanReviewService
        {
            RegisterDecisionException = new InvalidOperationException("RequestId não encontrado na fila de revisão.")
        });

        var response = await controller.RegisterDecision(
            new RegisterHumanReviewDecisionCommand(Guid.NewGuid(), "analyst@creditai.local", "APPROVED", "teste", 1000, false),
            CancellationToken.None);

        var notFound = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status404NotFound, notFound.StatusCode);
    }

    [Fact]
    public async Task HumanReview_RegisterBatch_WhenServiceSignalsDomainValidation_ShouldReturn400()
    {
        var controller = new HumanReviewController(new StubHumanReviewService
        {
            RegisterBatchException = new InvalidOperationException("Um ou mais RequestIds não existem na fila de revisão.")
        });

        var response = await controller.RegisterBatchDecision(
            new RegisterBatchHumanReviewDecisionCommand(Guid.NewGuid(), [Guid.NewGuid()], "APPROVED", "teste", 1000, false),
            CancellationToken.None);

        var badRequest = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);
    }

    [Fact]
    public async Task HumanReview_RegisterBatch_WhenServiceSignalsNotFound_ShouldReturn404()
    {
        var controller = new HumanReviewController(new StubHumanReviewService
        {
            RegisterBatchException = new InvalidOperationException("RequestId não encontrado.")
        });

        var response = await controller.RegisterBatchDecision(
            new RegisterBatchHumanReviewDecisionCommand(Guid.NewGuid(), [Guid.NewGuid()], "APPROVED", "teste", 1000, false),
            CancellationToken.None);

        var notFound = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status404NotFound, notFound.StatusCode);
    }

    [Fact]
    public async Task HumanReview_RegisterBatch_WhenServiceSignalsConcurrency_ShouldReturn409()
    {
        var controller = new HumanReviewController(new StubHumanReviewService
        {
            RegisterBatchException = new InvalidOperationException("Conflito concorrente ao processar lote.")
        });

        var response = await controller.RegisterBatchDecision(
            new RegisterBatchHumanReviewDecisionCommand(Guid.NewGuid(), [Guid.NewGuid()], "APPROVED", "teste", 1000, false),
            CancellationToken.None);

        var conflict = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(StatusCodes.Status409Conflict, conflict.StatusCode);
    }

    private sealed class StubDecisionPipeline : ICreditDecisionPipeline
    {
        public Exception? Exception { get; set; }

        public Task<CreditDecisionSnapshot> BuildDecisionSnapshotAsync(Guid requestId, CancellationToken ct)
        {
            if (Exception is not null) throw Exception;
            return Task.FromResult(new CreditDecisionSnapshot(
                requestId, 700, 0.1, "MEDIUM", "test-v1", ["ratio"], "narrativa", true,
                "LOW", true, false, 0.32m, 2.1m, true,
                Guid.NewGuid(), Guid.NewGuid(), "APPROVED", "PACKAGE_READY",
                "consumer-challenger-v1.0.0", 0.11, 0.02, 0.08, false));
        }
    }

    private sealed class StubIntakeService : ICreditRequestIntakeService
    {
        public Task<CreditRequestDto> CreateAsync(CreateCreditRequestCommand command, CancellationToken ct)
        {
            return Task.FromResult(new CreditRequestDto(
                Guid.NewGuid(),
                command.TenantId,
                command.ApplicantType,
                command.Segment,
                command.AmountRequested,
                command.TermMonths,
                command.Purpose,
                CreditRequestStatus.Intake,
                DateTimeOffset.UtcNow,
                command.Consents ?? new CreditRequestConsents(true, true),
                command.ApplicantMarket ?? ApplicantMarket.Portugal,
                command.SubjectTaxId));
        }

        public Task<CreditRequestDto?> GetByIdAsync(Guid requestId, CancellationToken ct) => Task.FromResult<CreditRequestDto?>(null);

        public Task<CreditRequestDto?> GetLatestBySubjectTaxIdAsync(string subjectTaxId, CancellationToken ct) =>
            Task.FromResult<CreditRequestDto?>(null);

        public Task<IReadOnlyList<CreditRequestDto>> GetLatestAsync(int take, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CreditRequestDto>>([]);
    }

    private sealed class StubHumanReviewService : IHumanReviewService
    {
        public Exception? EnqueueException { get; set; }
        public Exception? RegisterDecisionException { get; set; }
        public Exception? RegisterBatchException { get; set; }

        public Task<HumanReviewQueueItemDto> EnqueueRequestAsync(EnqueueHumanReviewRequestCommand command, CancellationToken ct)
        {
            if (EnqueueException is not null) throw EnqueueException;
            return Task.FromResult(new HumanReviewQueueItemDto(command.RequestId, 700, "MEDIUM", "Aprovar", command.Reviewer, DateTimeOffset.UtcNow));
        }

        public Task<IReadOnlyList<HumanReviewQueueItemDto>> GetQueueAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<HumanReviewQueueItemDto>>([]);

        public Task<IReadOnlyList<HumanReviewDecisionHistoryDto>> GetDecisionHistoryAsync(int take, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<HumanReviewDecisionHistoryDto>>([]);

        public Task<HumanReviewDecisionDto> RegisterDecisionAsync(RegisterHumanReviewDecisionCommand command, CancellationToken ct)
        {
            if (RegisterDecisionException is not null) throw RegisterDecisionException;
            return Task.FromResult(new HumanReviewDecisionDto(command.RequestId, command.Reviewer, command.Decision, DateTimeOffset.UtcNow));
        }

        public Task<IReadOnlyList<HumanReviewDecisionDto>> RegisterBatchDecisionsAsync(RegisterBatchHumanReviewDecisionCommand command, CancellationToken ct)
        {
            if (RegisterBatchException is not null) throw RegisterBatchException;
            return Task.FromResult<IReadOnlyList<HumanReviewDecisionDto>>([]);
        }
    }
}
