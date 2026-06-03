using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.IntegrationTests;

internal static class ModelRegistryTestFactory
{
    public static IModelRegistryService CreateService(string? approvedVersion = null, ApplicantSegment segment = ApplicantSegment.Consumer) =>
        new StubModelRegistryService(approvedVersion, segment);

    private sealed class StubModelRegistryService : IModelRegistryService
    {
        private readonly string? _approvedVersion;
        private readonly ApplicantSegment _segment;

        public StubModelRegistryService(string? approvedVersion, ApplicantSegment segment)
        {
            _approvedVersion = approvedVersion;
            _segment = segment;
        }

        public Task<IReadOnlyList<ModelRegistryEntryDto>> GetEntriesAsync(ApplicantSegment? segment, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ModelRegistryEntryDto>>([]);

        public Task<ModelRegistryEntryDto> RegisterDraftAsync(RegisterModelDraftCommand command, CancellationToken ct) =>
            throw new NotImplementedException();

        public Task<ModelRegistryEntryDto> ApproveAsync(ApproveModelCommand command, CancellationToken ct) =>
            throw new NotImplementedException();

        public Task<ModelRegistryEntryDto?> GetCurrentApprovedAsync(ApplicantSegment segment, CancellationToken ct)
        {
            if (_approvedVersion is null || segment != _segment)
                return Task.FromResult<ModelRegistryEntryDto?>(null);

            return Task.FromResult<ModelRegistryEntryDto?>(new ModelRegistryEntryDto(
                Guid.NewGuid(),
                segment,
                _approvedVersion,
                "APPROVED",
                "ok",
                null,
                "modelrisk@creditai.local",
                DateTimeOffset.UtcNow,
                "supervisor@creditai.local",
                DateTimeOffset.UtcNow,
                "https://model-cards.creditai.local/stub",
                ModelRegistryTestHelper.CompliantMetrics,
                true,
                "validator@creditai.local"));
        }
    }
}
