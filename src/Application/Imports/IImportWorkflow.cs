namespace InvestAdvisor.Application.Imports;

public interface IImportWorkflow
{
    Task<ImportJobView> CreateAsync(
        string ownerId,
        Guid accountId,
        string fileName,
        Stream content,
        long contentLength,
        CancellationToken cancellationToken);

    Task<ImportJobView?> GetAsync(
        string ownerId,
        Guid jobId,
        CancellationToken cancellationToken);

    Task<ImportJobView?> ConfirmAsync(
        string ownerId,
        Guid jobId,
        CancellationToken cancellationToken);

    Task<ImportJobView?> CancelAsync(
        string ownerId,
        Guid jobId,
        CancellationToken cancellationToken);
}
