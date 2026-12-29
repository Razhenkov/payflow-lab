using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Merchants;

namespace PayFlowLab.UnitTests.Domain.Merchants;

public class MerchantTests
{
    private static readonly Currency Eur = Currency.Create("EUR");

    private static Merchant NewMerchant(string? category = "5814") =>
        Merchant.Create("  Simulated Coffee Shop ", "bg", Eur, category, TestData.Now);

    [Fact]
    public void Create_NormalisesInputAndStartsActive()
    {
        var merchant = NewMerchant();

        Assert.NotEqual(Guid.Empty, merchant.Id);
        Assert.Equal(7, merchant.Id.Version);
        Assert.Equal("Simulated Coffee Shop", merchant.Name);
        Assert.Equal("BG", merchant.CountryCode);
        Assert.Equal(Eur, merchant.DefaultCurrency);
        Assert.Equal("5814", merchant.MerchantCategoryCode);
        Assert.Equal(MerchantStatus.Active, merchant.Status);
        Assert.True(merchant.IsActive);
        Assert.Equal(TestData.Now, merchant.CreatedAtUtc);
        Assert.Equal(TestData.Now, merchant.UpdatedAtUtc);
    }

    [Fact]
    public void Create_GeneratesDifferentIds()
    {
        Assert.NotEqual(NewMerchant().Id, NewMerchant().Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Create_WithoutCategory_StoresNull(string? category)
    {
        Assert.Null(NewMerchant(category).MerchantCategoryCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_RejectsBlankName(string name)
    {
        Assert.Throws<DomainException>(() => Merchant.Create(name, "BG", Eur, null, TestData.Now));
    }

    [Fact]
    public void Create_RejectsTooLongName()
    {
        var name = new string('a', Merchant.MaxNameLength + 1);

        Assert.Throws<DomainException>(() => Merchant.Create(name, "BG", Eur, null, TestData.Now));
    }

    [Theory]
    [InlineData("B")]
    [InlineData("BGR")]
    [InlineData("B1")]
    [InlineData("")]
    public void Create_RejectsInvalidCountryCode(string country)
    {
        Assert.Throws<DomainException>(() => Merchant.Create("Shop", country, Eur, null, TestData.Now));
    }

    [Theory]
    [InlineData("581")]
    [InlineData("58145")]
    [InlineData("58a4")]
    public void Create_RejectsInvalidCategoryCode(string category)
    {
        Assert.Throws<DomainException>(() => Merchant.Create("Shop", "BG", Eur, category, TestData.Now));
    }

    [Fact]
    public void Create_RejectsNonUtcTime()
    {
        var local = DateTime.SpecifyKind(TestData.Now, DateTimeKind.Local);

        Assert.Throws<DomainException>(() => Merchant.Create("Shop", "BG", Eur, null, local));
    }

    [Fact]
    public void CreateWithId_UsesTheGivenIdAndRejectsEmpty()
    {
        var id = Guid.Parse("11111111-1111-7111-8111-111111111111");

        Assert.Equal(id, Merchant.CreateWithId(id, "Shop", "BG", Eur, null, TestData.Now).Id);
        Assert.Throws<DomainException>(() => Merchant.CreateWithId(Guid.Empty, "Shop", "BG", Eur, null, TestData.Now));
    }

    [Fact]
    public void Update_ReplacesDetailsAndTouchesUpdatedAt()
    {
        var merchant = NewMerchant();
        var later = TestData.Now.AddMinutes(5);

        merchant.Update("Renamed", "de", Currency.Create("USD"), null, later);

        Assert.Equal("Renamed", merchant.Name);
        Assert.Equal("DE", merchant.CountryCode);
        Assert.Equal("USD", merchant.DefaultCurrency.Code);
        Assert.Null(merchant.MerchantCategoryCode);
        Assert.Equal(later, merchant.UpdatedAtUtc);
        Assert.Equal(TestData.Now, merchant.CreatedAtUtc);
    }

    [Fact]
    public void Update_WithInvalidDetails_LeavesTheMerchantUnchanged()
    {
        var merchant = NewMerchant();

        Assert.Throws<DomainException>(() => merchant.Update("Renamed", "XYZ", Eur, null, TestData.Now.AddMinutes(1)));

        Assert.Equal("Simulated Coffee Shop", merchant.Name);
        Assert.Equal(TestData.Now, merchant.UpdatedAtUtc);
    }

    [Fact]
    public void SuspendAndActivate_ChangeStatusAndUpdatedAt()
    {
        var merchant = NewMerchant();
        var t1 = TestData.Now.AddMinutes(1);
        var t2 = TestData.Now.AddMinutes(2);

        merchant.Suspend(t1);
        Assert.Equal(MerchantStatus.Suspended, merchant.Status);
        Assert.False(merchant.IsActive);
        Assert.Equal(t1, merchant.UpdatedAtUtc);

        merchant.Activate(t2);
        Assert.Equal(MerchantStatus.Active, merchant.Status);
        Assert.Equal(t2, merchant.UpdatedAtUtc);
    }

    [Fact]
    public void StatusChanges_AreIdempotent()
    {
        var merchant = NewMerchant();

        merchant.Activate(TestData.Now.AddMinutes(1));
        Assert.Equal(TestData.Now, merchant.UpdatedAtUtc);

        merchant.Suspend(TestData.Now.AddMinutes(2));
        merchant.Suspend(TestData.Now.AddMinutes(3));
        Assert.Equal(TestData.Now.AddMinutes(2), merchant.UpdatedAtUtc);
    }
}
