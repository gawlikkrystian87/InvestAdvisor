using System.Security.Claims;
using InvestAdvisor.Application.Imports;
using InvestAdvisor.Infrastructure.Imports;
using Microsoft.AspNetCore.Mvc;

namespace InvestAdvisor.Server.Imports;

public static class ImportEndpointExtensions
{
    private const int MultipartOverheadBytes = 64 * 1024;

    public static IEndpointRouteBuilder MapImportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var imports = endpoints.MapGroup("/api/imports").RequireAuthorization();

        imports.MapPost("", CreateAsync)
            .WithMetadata(
                new RequestSizeLimitAttribute(
                    ImportWorkflowService.MaximumFileSizeBytes + MultipartOverheadBytes),
                new RequestFormLimitsAttribute
                {
                    MultipartBodyLengthLimit =
                        ImportWorkflowService.MaximumFileSizeBytes + MultipartOverheadBytes
                })
            .AddEndpointFilter<AntiforgeryEndpointFilter>();

        imports.MapGet("/{jobId:guid}", GetAsync);
        imports.MapPost("/{jobId:guid}/confirm", ConfirmAsync)
            .AddEndpointFilter<AntiforgeryEndpointFilter>();
        imports.MapPost("/{jobId:guid}/cancel", CancelAsync)
            .AddEndpointFilter<AntiforgeryEndpointFilter>();

        return endpoints;
    }

    private static async Task<IResult> CreateAsync(
        HttpContext context,
        IImportWorkflow workflow,
        CancellationToken cancellationToken)
    {
        if (!context.Request.HasFormContentType)
            return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);

        var form = await context.Request.ReadFormAsync(cancellationToken);
        if (!Guid.TryParse(form["accountId"], out var accountId) || form.Files.Count != 1)
            return Results.BadRequest(new { code = "invalid_upload_request" });

        var file = form.Files[0];
        await using var content = file.OpenReadStream();

        try
        {
            var job = await workflow.CreateAsync(
                GetOwnerId(context),
                accountId,
                file.FileName,
                content,
                file.Length,
                cancellationToken);
            return Results.Accepted($"/api/imports/{job.Id}", job);
        }
        catch (ImportWorkflowException exception)
        {
            return WorkflowError(exception);
        }
    }

    private static async Task<IResult> GetAsync(
        Guid jobId,
        HttpContext context,
        IImportWorkflow workflow,
        CancellationToken cancellationToken)
    {
        var job = await workflow.GetAsync(GetOwnerId(context), jobId, cancellationToken);
        return job is null ? Results.NotFound() : Results.Ok(job);
    }

    private static async Task<IResult> ConfirmAsync(
        Guid jobId,
        HttpContext context,
        IImportWorkflow workflow,
        CancellationToken cancellationToken)
    {
        try
        {
            var job = await workflow.ConfirmAsync(GetOwnerId(context), jobId, cancellationToken);
            return job is null ? Results.NotFound() : Results.Ok(job);
        }
        catch (ImportWorkflowException exception)
        {
            return WorkflowError(exception);
        }
    }

    private static async Task<IResult> CancelAsync(
        Guid jobId,
        HttpContext context,
        IImportWorkflow workflow,
        CancellationToken cancellationToken)
    {
        var job = await workflow.CancelAsync(GetOwnerId(context), jobId, cancellationToken);
        return job is null ? Results.NotFound() : Results.Ok(job);
    }

    private static string GetOwnerId(HttpContext context) =>
        context.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The authenticated owner identifier is missing.");

    private static IResult WorkflowError(ImportWorkflowException exception) =>
        Results.Json(
            new { code = exception.Code, message = exception.Message },
            statusCode: exception.StatusCode);
}
