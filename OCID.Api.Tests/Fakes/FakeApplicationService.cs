using OCID.Application.Common;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;
using OCID.Domain.Dto.Applications;

namespace OCID.Api.Tests.Fakes;

/// <summary>Service d'applications dont les réponses sont fixées par le test ; mémorise les arguments reçus.</summary>
internal sealed class FakeApplicationService : IApplicationService
{
    public static readonly ApplicationDto Sample = new(
        Guid.Parse("018f0000-0000-7000-8000-0000000000a1"),
        "CRM",
        "0123456789abcdef0123456789abcdef",
        IsConfidential: true,
        IsFirstParty: false,
        ["https://crm.example/callback"],
        ["openid"],
        DateTimeOffset.Parse("2026-12-01T10:00:00Z"),
        DateTimeOffset.Parse("2026-12-01T10:00:00Z"));

    public static readonly ApplicationCredentialsDto SampleCredentials = new(Sample, "s3cr3t-shown-once");

    public Paged<ApplicationDto> QueryResult { get; set; } = new([Sample], 1, 0, PageQuery.DefaultTake);
    public ServiceResult<ApplicationDto> GetResult { get; set; } = ServiceResult<ApplicationDto>.Ok(Sample);
    public ServiceResult<ApplicationCredentialsDto> CreateResult { get; set; } =
        ServiceResult<ApplicationCredentialsDto>.Created(SampleCredentials);
    public ServiceResult<ApplicationDto> UpdateResult { get; set; } = ServiceResult<ApplicationDto>.Ok(Sample);
    public ServiceResult<ApplicationCredentialsDto> RegenerateResult { get; set; } =
        ServiceResult<ApplicationCredentialsDto>.Ok(SampleCredentials);
    public ServiceResult DeleteResult { get; set; } = ServiceResult.Success();

    public PageQuery? LastQuery { get; private set; }
    public Guid? LastId { get; private set; }
    public CreateApplicationRequest? LastCreate { get; private set; }
    public UpdateApplicationRequest? LastUpdate { get; private set; }

    public Task<Paged<ApplicationDto>> QueryAsync(PageQuery query, CancellationToken cancellationToken = default)
    {
        LastQuery = query;
        return Task.FromResult(QueryResult);
    }

    public Task<ServiceResult<ApplicationDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        LastId = id;
        return Task.FromResult(GetResult);
    }

    public Task<ServiceResult<ApplicationCredentialsDto>> CreateAsync(
        CreateApplicationRequest request, CancellationToken cancellationToken = default)
    {
        LastCreate = request;
        return Task.FromResult(CreateResult);
    }

    public Task<ServiceResult<ApplicationDto>> UpdateAsync(
        Guid id, UpdateApplicationRequest request, CancellationToken cancellationToken = default)
    {
        LastId = id;
        LastUpdate = request;
        return Task.FromResult(UpdateResult);
    }

    public Task<ServiceResult<ApplicationCredentialsDto>> RegenerateSecretAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        LastId = id;
        return Task.FromResult(RegenerateResult);
    }

    public Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        LastId = id;
        return Task.FromResult(DeleteResult);
    }
}
