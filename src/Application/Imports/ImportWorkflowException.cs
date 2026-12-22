namespace InvestAdvisor.Application.Imports;

public sealed class ImportWorkflowException(
    string code,
    string message,
    int statusCode) : Exception(message)
{
    public string Code { get; } = code;

    public int StatusCode { get; } = statusCode;
}
