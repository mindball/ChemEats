using Domain.Entities;
using Domain.Infrastructure.Identity;
using Domain.Models.Obligations;
using Domain.Repositories.Obligations;
using MapsterMapper;
using Microsoft.AspNetCore.Identity;
using Shared;
using Shared.DTOs.Obligations;
using WebApi.Infrastructure.Filters;

namespace WebApi.Routes.Obligations;

// Employee-specific values attached to expense types (e.g. GSM numbers for the GSM fee).
public static class AdminObligationIdentifiersEndpoints
{
    public static void MapAdminObligationIdentifierEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup(ApiRoutes.AdminObligationIdentifiers.Base)
            .RequireAuthorization("AdminPolicy");

        group.MapGet("/", GetIdentifiersAsync)
            .AddEndpointFilter<AuthorizedRequestLoggingFilter>();
        group.MapPost("/", CreateIdentifierAsync)
            .AddEndpointFilter<AuthorizedRequestLoggingFilter>();
        group.MapDelete(ApiRoutes.AdminObligationIdentifiers.ByIdRoute, DeleteIdentifierAsync)
            .AddEndpointFilter<AuthorizedRequestLoggingFilter>();
    }

    private static async Task<IResult> GetIdentifiersAsync(
        Guid? obligationTypeId,
        string? userId,
        string? search,
        IObligationIdentifierRepository identifierRepository,
        IMapper mapper,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<ObligationIdentifierItem> items = await identifierRepository.GetAllAsync(
                obligationTypeId,
                userId,
                search,
                cancellationToken);

            List<ObligationIdentifierDto> dtos = items.Select(mapper.Map<ObligationIdentifierDto>).ToList();

            logger.LogInformation(
                "Admin retrieved {IdentifierCount} employee identifiers (type {TypeId}, user {UserId}, search {Search})",
                dtos.Count,
                obligationTypeId,
                userId,
                search);

            return Results.Ok(dtos);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving employee identifiers: {ErrorMessage}", ex.Message);
            throw;
        }
    }

    private static async Task<IResult> CreateIdentifierAsync(
        CreateObligationIdentifierDto? requestDto,
        IObligationIdentifierRepository identifierRepository,
        IObligationTypeRepository obligationTypeRepository,
        UserManager<ApplicationUser> userManager,
        HttpContext httpContext,
        IMapper mapper,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            if (requestDto is null)
            {
                logger.LogWarning("Create identifier rejected - request body is missing");
                return Results.BadRequest("Request body is required.");
            }

            if (string.IsNullOrWhiteSpace(requestDto.UserId))
            {
                logger.LogWarning("Create identifier rejected - user ID is required");
                return Results.BadRequest("User ID is required.");
            }

            if (string.IsNullOrWhiteSpace(requestDto.Value))
            {
                logger.LogWarning("Create identifier rejected for user {UserId} - value is required", requestDto.UserId);
                return Results.BadRequest("Value is required.");
            }

            if (requestDto.Label is not null && requestDto.Label.Trim().Length > EmployeeObligationIdentifier.LabelMaxLength)
            {
                logger.LogWarning("Create identifier rejected for user {UserId} - label too long", requestDto.UserId);
                return Results.BadRequest($"Label cannot be longer than {EmployeeObligationIdentifier.LabelMaxLength} characters.");
            }

            ApplicationUser? admin = await userManager.GetUserAsync(httpContext.User);
            if (admin is null)
                return Results.Unauthorized();

            ApplicationUser? employee = await userManager.FindByIdAsync(requestDto.UserId);
            if (employee is null)
            {
                logger.LogWarning("Create identifier rejected - employee {UserId} not found", requestDto.UserId);
                return Results.NotFound("Employee not found.");
            }

            ObligationType? obligationType = await obligationTypeRepository.GetByIdAsync(requestDto.ObligationTypeId, cancellationToken);
            if (obligationType is null)
            {
                logger.LogWarning("Create identifier rejected - expense type {TypeId} not found", requestDto.ObligationTypeId);
                return Results.BadRequest("Unknown expense type.");
            }

            if (obligationType.IdentifierKind == ObligationIdentifierKind.None)
            {
                logger.LogWarning("Create identifier rejected - expense type {TypeId} does not use identifiers", obligationType.Id);
                return Results.BadRequest("This expense type does not use employee identifiers.");
            }

            string? normalized = EmployeeObligationIdentifier.Normalize(obligationType.IdentifierKind, requestDto.Value);
            if (normalized is null)
            {
                logger.LogWarning("Create identifier rejected for user {UserId} - invalid {Kind} value",
                    requestDto.UserId,
                    obligationType.IdentifierKind);
                return Results.BadRequest(obligationType.IdentifierKind == ObligationIdentifierKind.GsmNumber
                    ? "Invalid GSM number."
                    : "Invalid value.");
            }

            string? ownerUserId = await identifierRepository.GetOwnerUserIdAsync(obligationType.Id, normalized, cancellationToken);
            if (ownerUserId is not null)
            {
                logger.LogWarning("Create identifier rejected - {Value} already belongs to user {OwnerId}", normalized, ownerUserId);
                return Results.Conflict(ownerUserId == employee.Id
                    ? "The employee already has this value."
                    : "This value already belongs to another employee.");
            }

            EmployeeObligationIdentifier identifier = EmployeeObligationIdentifier.Create(
                employee.Id,
                obligationType,
                requestDto.Value,
                requestDto.Label,
                DateTime.Now);

            await identifierRepository.AddAsync(identifier, cancellationToken);

            ObligationIdentifierItem? created = await identifierRepository.GetItemByIdAsync(identifier.Id, cancellationToken);
            if (created is null)
                return Results.Problem("The identifier was saved but could not be loaded.");

            logger.LogInformation(
                "Admin {AdminName} ({AdminId}) added identifier {IdentifierId} {Value} ({TypeName}) for user {UserId}",
                admin.UserName,
                admin.Id,
                identifier.Id,
                identifier.Value,
                obligationType.Name,
                employee.Id);

            return Results.Created(ApiRoutes.AdminObligationIdentifiers.ById(identifier.Id), mapper.Map<ObligationIdentifierDto>(created));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating identifier for user {UserId}: {ErrorMessage}", requestDto?.UserId, ex.Message);
            throw;
        }
    }

    private static async Task<IResult> DeleteIdentifierAsync(
        Guid identifierId,
        IObligationIdentifierRepository identifierRepository,
        UserManager<ApplicationUser> userManager,
        HttpContext httpContext,
        ILogger<Program> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            ApplicationUser? admin = await userManager.GetUserAsync(httpContext.User);
            if (admin is null)
                return Results.Unauthorized();

            bool deleted = await identifierRepository.DeleteAsync(identifierId, cancellationToken);
            if (!deleted)
            {
                logger.LogWarning("Delete identifier rejected - identifier {IdentifierId} not found", identifierId);
                return Results.NotFound("Identifier not found.");
            }

            logger.LogInformation(
                "Admin {AdminName} ({AdminId}) deleted identifier {IdentifierId}",
                admin.UserName,
                admin.Id,
                identifierId);

            return Results.NoContent();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting identifier {IdentifierId}: {ErrorMessage}", identifierId, ex.Message);
            throw;
        }
    }
}
