using PayFlowLab.Application.Common;
using PayFlowLab.Application.Merchants;
using PayFlowLab.Application.Merchants.ChangeMerchantStatus;
using PayFlowLab.Application.Merchants.CreateMerchant;
using PayFlowLab.Application.Merchants.GetMerchant;
using PayFlowLab.Application.Merchants.UpdateMerchant;
using PayFlowLab.Domain.Merchants;
using PayFlowLab.UnitTests.TestDoubles;

namespace PayFlowLab.UnitTests.Application.Merchants;

public class MerchantHandlerTests
{
    private static readonly MerchantDetails ValidDetails = new(" Simulated Coffee Shop ", "bg", "eur", "5814");

    private readonly InMemoryMerchantRepository _repository = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(TestData.Now));
    private readonly MerchantDetailsValidator _validator = new();

    private async Task<MerchantDto> CreateAsync()
    {
        var result = await new CreateMerchantHandler(_repository, _validator, _time)
            .HandleAsync(ValidDetails, CancellationToken.None);
        return result.Value!;
    }

    [Fact]
    public async Task Create_StoresAnActiveMerchantWithGeneratedId()
    {
        var merchant = await CreateAsync();

        Assert.NotEqual(Guid.Empty, merchant.MerchantId);
        Assert.Equal("Simulated Coffee Shop", merchant.Name);
        Assert.Equal("BG", merchant.CountryCode);
        Assert.Equal("EUR", merchant.DefaultCurrency);
        Assert.Equal("5814", merchant.MerchantCategoryCode);
        Assert.Equal(MerchantStatus.Active, merchant.Status);
        Assert.Equal(TestData.Now, merchant.CreatedAtUtc);
        Assert.Single(_repository.All);
    }

    [Fact]
    public async Task Create_WithInvalidDetails_ReturnsFieldErrorsAndStoresNothing()
    {
        var result = await new CreateMerchantHandler(_repository, _validator, _time)
            .HandleAsync(new MerchantDetails("", "BGR", "JPY", "12"), CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal(
            ["countryCode", "defaultCurrency", "merchantCategoryCode", "name"],
            result.Error.FieldErrors!.Keys.Order());
        Assert.Empty(_repository.All);
    }

    [Fact]
    public async Task Get_ReturnsTheMerchantOrNotFound()
    {
        var created = await CreateAsync();
        var handler = new GetMerchantHandler(_repository);

        var found = await handler.HandleAsync(created.MerchantId, CancellationToken.None);
        var missing = await handler.HandleAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(created, found.Value);
        Assert.Equal(ErrorType.NotFound, missing.Error!.Type);
        Assert.Equal("merchant_not_found", missing.Error.Code);
    }

    [Fact]
    public async Task Update_ReplacesDetails()
    {
        var created = await CreateAsync();
        _time.Advance(TimeSpan.FromMinutes(5));

        var result = await new UpdateMerchantHandler(_repository, _validator, _time).HandleAsync(
            created.MerchantId, new MerchantDetails("Renamed", "DE", "USD", null), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Renamed", result.Value.Name);
        Assert.Equal("USD", result.Value.DefaultCurrency);
        Assert.Null(result.Value.MerchantCategoryCode);
        Assert.Equal(TestData.Now.AddMinutes(5), result.Value.UpdatedAtUtc);
        Assert.Equal(created.CreatedAtUtc, result.Value.CreatedAtUtc);
    }

    [Fact]
    public async Task Update_ValidatesBeforeLookingUp()
    {
        var result = await new UpdateMerchantHandler(_repository, _validator, _time).HandleAsync(
            Guid.NewGuid(), new MerchantDetails(null, "BG", "EUR", null), CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
    }

    [Fact]
    public async Task Update_UnknownMerchant_IsNotFound()
    {
        var result = await new UpdateMerchantHandler(_repository, _validator, _time).HandleAsync(
            Guid.NewGuid(), ValidDetails, CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }

    [Fact]
    public async Task Update_ConcurrentChange_IsAConflict()
    {
        var created = await CreateAsync();
        _repository.SimulateConcurrencyConflict = true;

        var result = await new UpdateMerchantHandler(_repository, _validator, _time).HandleAsync(
            created.MerchantId, ValidDetails, CancellationToken.None);

        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("merchant_changed_concurrently", result.Error.Code);
    }

    [Fact]
    public async Task ChangeStatus_SuspendsAndReactivates()
    {
        var created = await CreateAsync();
        var handler = new ChangeMerchantStatusHandler(_repository, _time);

        var suspended = await handler.HandleAsync(created.MerchantId, MerchantStatus.Suspended, CancellationToken.None);
        var active = await handler.HandleAsync(created.MerchantId, MerchantStatus.Active, CancellationToken.None);

        Assert.Equal(MerchantStatus.Suspended, suspended.Value!.Status);
        Assert.Equal(MerchantStatus.Active, active.Value!.Status);
    }

    [Fact]
    public async Task ChangeStatus_ToCurrentStatus_ReturnsMerchantWithoutSaving()
    {
        var created = await CreateAsync();
        var savesBefore = _repository.SaveCount;

        var result = await new ChangeMerchantStatusHandler(_repository, _time)
            .HandleAsync(created.MerchantId, MerchantStatus.Active, CancellationToken.None);

        Assert.Equal(MerchantStatus.Active, result.Value!.Status);
        Assert.Equal(savesBefore, _repository.SaveCount);
    }

    [Fact]
    public async Task ChangeStatus_UnknownMerchant_IsNotFound()
    {
        var result = await new ChangeMerchantStatusHandler(_repository, _time)
            .HandleAsync(Guid.NewGuid(), MerchantStatus.Suspended, CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
    }
}
