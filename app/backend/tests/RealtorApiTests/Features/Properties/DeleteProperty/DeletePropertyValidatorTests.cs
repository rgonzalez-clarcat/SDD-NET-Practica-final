using RealtorApi.Features.Properties.DeleteProperty;

namespace RealtorApiTests.Features.Properties.DeleteProperty;

public sealed class DeletePropertyValidatorTests
{
    private readonly DeletePropertyValidator _validator = new();

    [Fact]
    public async Task Validate_AceptaUuidCanonico()
    {
        var command = DeletePropertyCommand.Create("a1f0e2d4-7c81-4d12-9e61-0b7f0b1a1001");

        var result = await _validator.ValidateAsync(command);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("no-es-uuid")]
    [InlineData("a1f0e2d47c814d129e610b7f0b1a1001")]
    [InlineData("{a1f0e2d4-7c81-4d12-9e61-0b7f0b1a1001}")]
    public async Task Validate_RechazaFormatoNoCanonico(string rawId)
    {
        var command = DeletePropertyCommand.Create(rawId);

        var result = await _validator.ValidateAsync(command);

        Assert.False(result.IsValid);
    }
}
