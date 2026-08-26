namespace LuxeWear.Application.Interfaces;

public interface IInvoicePdfService
{
    Task<byte[]> GeneratePdfAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<string> GenerateAndSaveAsync(Guid orderId, string? outputDirectory = null, CancellationToken cancellationToken = default);
}
