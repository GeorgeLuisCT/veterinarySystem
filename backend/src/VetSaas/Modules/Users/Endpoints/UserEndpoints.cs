using VetSaas.Modules.Branches.Application;
using VetSaas.Modules.Users.Application;
using VetSaas.Modules.Users.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Validation;

namespace VetSaas.Modules.Users.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        // Autenticación (ADR 0003 §1). La empresa llega en X-Tenant (la URL); el BFF del frontend guarda los tokens en
        // cookies HttpOnly y los envía aquí: el navegador nunca los lee.
        var auth = app.MapGroup("/api/auth").WithTags("Auth");

        auth.MapPost("/login", async (LoginRequest request, IAuthService service, CancellationToken ct) =>
            Results.Ok(await service.LoginAsync(request, ct)));

        auth.MapPost("/refresh", async (RefreshRequest request, IAuthService service, CancellationToken ct) =>
            Results.Ok(await service.RefreshAsync(request, ct)));

        auth.MapPost("/logout", async (LogoutRequest request, IAuthService service, CancellationToken ct) =>
        {
            await service.LogoutAsync(request, ct);
            return Results.Ok(new MessageResponse("Sesión cerrada"));
        });

        auth.MapGet("/me", async (ICurrentUser current, IUserService service, CancellationToken ct) =>
            Results.Ok(await service.GetUserInfoAsync(current.RequireUserId(), current.BranchId, ct)));

        auth.MapPost("/select-branch", async (SelectBranchRequest request, IAuthService service, CancellationToken ct) =>
            Results.Ok(await service.SelectBranchAsync(request, ct)));

        auth.MapPost("/change-password", async (ChangePasswordRequest request, IAuthService service, CancellationToken ct) =>
        {
            await service.ChangePasswordAsync(request, ct);
            return Results.Ok(new MessageResponse("Contraseña actualizada. Cerramos tus otras sesiones"));
        }).Validate<ChangePasswordRequest>();

        auth.MapPost("/forgot-password", async (ForgotPasswordRequest request, IAuthService service, CancellationToken ct) =>
        {
            await service.ForgotPasswordAsync(request, ct);
            return Results.Ok(new MessageResponse(AuthService.ForgotPasswordMessage));
        });

        auth.MapPost("/reset-password", async (ResetPasswordRequest request, IAuthService service, CancellationToken ct) =>
        {
            await service.ResetPasswordAsync(request, ct);
            return Results.Ok(new MessageResponse("Contraseña actualizada. Ya puedes iniciar sesión"));
        }).Validate<ResetPasswordRequest>();

        var users = app.MapGroup("/api/user").WithTags("Users");

        users.MapGet("/info", async (ICurrentUser current, IUserService service, CancellationToken ct) =>
            Results.Ok(await service.GetUserInfoAsync(current.RequireUserId(), current.BranchId, ct)));

        users.MapGet("/list", async (bool active, IUserService service, IBranchScope scope, CancellationToken ct,
                int page = 0, int size = 10, Guid? branchId = null, string? q = null) =>
            Results.Ok(await service.GetAllUsersAsync(await scope.FilterAsync(branchId, ct), active, page, size, q, ct)));

        users.MapGet("/{userId:guid}", async (Guid userId, IUserService service, CancellationToken ct) =>
            Results.Ok(await service.GetUserDetailAsync(userId, ct)));

        users.MapPatch("/{userId:guid}/status", async (Guid userId, UserStatusUpdateRequest request, ICurrentUser current,
                IUserService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateUserStatusAsync(userId, request.Active!.Value, current.UserId, ct)))
            .Validate<UserStatusUpdateRequest>();

        users.MapPatch("/{userId:guid}/email", async (Guid userId, UserEmailUpdateRequest request, IUserService service,
                CancellationToken ct) =>
            Results.Ok(await service.UpdateUserEmailAsync(userId, request.Email!, ct)))
            .Validate<UserEmailUpdateRequest>();

        users.MapDelete("/{userId:guid}", async (Guid userId, ICurrentUser current, IUserService service, CancellationToken ct) =>
        {
            await service.DeleteUserAsync(userId, current.UserId, ct);
            return Results.Ok(new MessageResponse("Usuario eliminado correctamente"));
        });

        users.MapPut("/{userId:guid}/roles", async (Guid userId, UserRolesUpdateRequest request, ICurrentUser current,
                IUserService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateUserRolesAsync(userId, request.Roles!, current.UserId, ct)))
            .Validate<UserRolesUpdateRequest>();

        // Roles editables de la clínica y catálogo de permisos (ADR 0003 §6).
        var roles = app.MapGroup("/api/roles").WithTags("Roles");
        roles.MapGet("/", async (IRoleService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        roles.MapGet("/permissions", (IRoleService service) => Results.Ok(service.Catalog()));
        roles.MapPost("/", async (RoleRequest request, IRoleService service, CancellationToken ct) =>
            Results.Ok(await service.CreateAsync(request, ct))).Validate<RoleRequest>();
        roles.MapPut("/{id:guid}", async (Guid id, RoleRequest request, IRoleService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateAsync(id, request, ct))).Validate<RoleRequest>();
        roles.MapDelete("/{id:guid}", async (Guid id, IRoleService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(id, ct);
            return Results.Ok(new MessageResponse("Rol eliminado"));
        });

        app.MapPost("/api/admin/register", async (RegisterRequest request, IUserService service, CancellationToken ct) =>
            Results.Ok(await service.RegisterUserAsync(request, ct)))
            .WithTags("Users")
            .Validate<RegisterRequest>();
    }
}
