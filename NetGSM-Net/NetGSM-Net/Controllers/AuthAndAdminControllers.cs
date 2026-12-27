using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NetGSM.Panel.Data;
using NetGSM.Panel.Security;
using NetGSM.Panel.Services;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;

namespace NetGSM.Panel.Controllers;

public sealed record LoginRequest(string Username, string Password);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record CreateUserRequest(string Username, string Email, string Password, string Role, List<Guid>? AssignedAccountIds);
public sealed record UpdateUserRequest(string? Email, string? Role, bool? IsActive, List<Guid>? AssignedAccountIds, bool? ResetLockout);
public sealed record UpsertAccountRequest(
    string Name,
    NetGsmEnvironment Environment,
    bool AllowProductionOperations,
    string? ApiKey,
    string? Username,
    string? Password,
    string? NetsippApiKey,
    string? NetsantralTenant,
    string? DefaultSender,
    int? DefaultIysBrandCode,
    string? EnabledServicesCsv,
    string? CustomSmsBaseUrl,
    string? CustomAuthBaseUrl,
    bool IsActive,
    int DailySmsLimit,
    int MonthlySmsLimit,
    int MaxRecipientsPerBatch);

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    PanelDatabase db,
    JwtTokenService jwt,
    AuditService audit,
    IOptions<PanelSecurityOptions> securityOptions) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var corr = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "Username and password are required.", correlationId: corr);
        }

        var username = request.Username.Trim();
        var user = await db.Users.FirstAsync(SqlFilter.Where("Username = @username", ("@username", username)), ct: ct);
        var opts = securityOptions.Value;

        if (user is null || !user.IsActive)
        {
            await audit.WriteAsync(null, username, "LOGIN_FAILED", "User", username, null, ip, corr, false, NetGsmErrorCodes.AuthFailed, "Invalid credentials or inactive account", ct);
            throw new NetGsmException(NetGsmErrorCodes.AuthFailed, "Invalid username or password.", correlationId: corr);
        }

        if (user.LockoutUntilUtc.HasValue && user.LockoutUntilUtc.Value > DateTimeOffset.UtcNow)
        {
            await audit.WriteAsync(user.Id, user.Username, "LOGIN_LOCKED", "User", user.Id.ToString("D"), null, ip, corr, false, NetGsmErrorCodes.AuthAccountLocked, "Locked out", ct);
            throw new NetGsmException(NetGsmErrorCodes.AuthAccountLocked, "Account is temporarily locked due to failed login attempts.", correlationId: corr);
        }

        if (!PasswordHasher.Verify(request.Password, user.PasswordHash))
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= Math.Max(3, opts.MaxFailedLoginAttempts))
            {
                user.LockoutUntilUtc = DateTimeOffset.UtcNow.AddMinutes(Math.Max(1, opts.LockoutMinutes));
            }

            await db.Users.UpdateAsync(user, ct);
            await audit.WriteAsync(user.Id, user.Username, "LOGIN_FAILED", "User", user.Id.ToString("D"), null, ip, corr, false, NetGsmErrorCodes.AuthFailed, $"Failed count={user.FailedLoginCount}", ct);
            throw new NetGsmException(NetGsmErrorCodes.AuthFailed, "Invalid username or password.", correlationId: corr);
        }

        user.FailedLoginCount = 0;
        user.LockoutUntilUtc = null;
        user.LastLoginUtc = DateTimeOffset.UtcNow;
        await db.Users.UpdateAsync(user, ct);

        var (token, expiresAt) = jwt.IssueToken(user);
        await audit.WriteAsync(user.Id, user.Username, "LOGIN_SUCCESS", "User", user.Id.ToString("D"), null, ip, corr, true, null, $"Role={user.Role}", ct);

        return Ok(new
        {
            success = true,
            accessToken = token,
            expiresAtUtc = expiresAt,
            user = new
            {
                user.Id,
                user.Username,
                user.Email,
                user.Role,
                permissions = PanelPermissions.GetPermissionsForRole(user.Role)
            }
        });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var userId = UserAccessGuard.GetUserId(User);
        var user = await db.Users.FindAsync(userId, ct);
        if (user is not null)
        {
            user.TokenVersion++;
            await db.Users.UpdateAsync(user, ct);
            await audit.WriteAsync(user.Id, user.Username, "LOGOUT", "User", user.Id.ToString("D"), null, HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.Items["CorrelationId"]?.ToString() ?? "", true, null, "Session token version incremented", ct);
        }

        return Ok(new { success = true, message = "Oturum sonlandırıldı." });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var userId = UserAccessGuard.GetUserId(User);
        var user = await db.Users.FindAsync(userId, ct)
            ?? throw new NetGsmException(NetGsmErrorCodes.AuthInvalidSession);

        return Ok(new
        {
            success = true,
            user = new
            {
                user.Id,
                user.Username,
                user.Email,
                user.Role,
                user.LastLoginUtc,
                permissions = PanelPermissions.GetPermissionsForRole(user.Role)
            }
        });
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 10)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "New password must be at least 10 characters long.");
        }

        var userId = UserAccessGuard.GetUserId(User);
        var user = await db.Users.FindAsync(userId, ct)
            ?? throw new NetGsmException(NetGsmErrorCodes.AuthInvalidSession);

        if (!PasswordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new NetGsmException(NetGsmErrorCodes.AuthFailed, "Current password is incorrect.");
        }

        user.PasswordHash = PasswordHasher.Hash(request.NewPassword);
        user.TokenVersion++;
        await db.Users.UpdateAsync(user, ct);

        await audit.WriteAsync(user.Id, user.Username, "PASSWORD_CHANGED", "User", user.Id.ToString("D"), null, HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.Items["CorrelationId"]?.ToString() ?? "", true, null, "Sessions revoked", ct);
        return Ok(new { success = true, message = "Parola güncellendi. Yeniden giriş yapmanız gerekir." });
    }
}

[ApiController]
[Route("api/accounts")]
[Authorize]
public sealed class AccountsController(
    PanelDatabase db,
    SecretProtector protector,
    NetGsmAccountClientFactory clientFactory,
    AuditService audit) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.AccountsRead);
        var user = await LoadCurrentUserAsync(ct);
        var allowed = UserAccessGuard.GetAllowedAccountIds(user);

        var filter = new SqlFilter();
        if (allowed is not null)
        {
            filter.And("Id IN (SELECT CAST(value AS uniqueidentifier) FROM OPENJSON(@allowed))", ("@allowed", allowed));
        }

        var items = await db.Accounts.ListAsync(filter, "Name", ct: ct);
        return Ok(new
        {
            success = true,
            accounts = items.Select(ToSafeDto)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] UpsertAccountRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.AccountsManage);
        var user = await LoadCurrentUserAsync(ct);
        ValidateAccountRequest(req);

        var account = new NetGsmAccount
        {
            Name = req.Name.Trim(),
            Environment = req.Environment,
            AllowProductionOperations = req.Environment == NetGsmEnvironment.Production && req.AllowProductionOperations,
            ProtectedApiKey = protector.Protect(req.ApiKey),
            ProtectedUsername = protector.Protect(req.Username),
            ProtectedPassword = protector.Protect(req.Password),
            ProtectedNetsippApiKey = protector.Protect(req.NetsippApiKey),
            NetsantralTenant = req.NetsantralTenant?.Trim(),
            DefaultSender = req.DefaultSender?.Trim(),
            DefaultIysBrandCode = req.DefaultIysBrandCode,
            EnabledServicesCsv = string.IsNullOrWhiteSpace(req.EnabledServicesCsv) ? "sms,otp,balance,webhooks" : req.EnabledServicesCsv.Trim().ToLowerInvariant(),
            CustomSmsBaseUrl = req.CustomSmsBaseUrl?.Trim(),
            CustomAuthBaseUrl = req.CustomAuthBaseUrl?.Trim(),
            IsActive = req.IsActive,
            DailySmsLimit = Math.Max(1, req.DailySmsLimit),
            MonthlySmsLimit = Math.Max(1, req.MonthlySmsLimit),
            MaxRecipientsPerBatch = Math.Clamp(req.MaxRecipientsPerBatch, 1, 100000)
        };

        await db.Accounts.InsertAsync(account, ct);

        await audit.WriteAsync(user.Id, user.Username, "ACCOUNT_CREATED", "NetGsmAccount", account.Id.ToString("D"), account.Id, HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.Items["CorrelationId"]?.ToString() ?? "", true, null, $"Env={account.Environment}, Services={account.EnabledServicesCsv}", ct);
        return CreatedAtAction(nameof(List), new { id = account.Id }, new { success = true, account = ToSafeDto(account) });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpsertAccountRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.AccountsManage);
        var user = await LoadCurrentUserAsync(ct);
        UserAccessGuard.EnsureAccountAccess(user, id);
        ValidateAccountRequest(req);

        var account = await db.Accounts.FindAsync(id, ct)
            ?? throw new NetGsmException(NetGsmErrorCodes.FileNotFound, "NetGSM account not found.");

        account.Name = req.Name.Trim();
        account.Environment = req.Environment;
        account.AllowProductionOperations = req.Environment == NetGsmEnvironment.Production && req.AllowProductionOperations;
        if (!string.IsNullOrWhiteSpace(req.ApiKey))
        {
            account.ProtectedApiKey = protector.Protect(req.ApiKey);
        }

        if (!string.IsNullOrWhiteSpace(req.Username))
        {
            account.ProtectedUsername = protector.Protect(req.Username);
        }

        if (!string.IsNullOrWhiteSpace(req.Password))
        {
            account.ProtectedPassword = protector.Protect(req.Password);
        }

        if (!string.IsNullOrWhiteSpace(req.NetsippApiKey))
        {
            account.ProtectedNetsippApiKey = protector.Protect(req.NetsippApiKey);
        }

        account.NetsantralTenant = req.NetsantralTenant?.Trim();
        account.DefaultSender = req.DefaultSender?.Trim();
        account.DefaultIysBrandCode = req.DefaultIysBrandCode;
        account.EnabledServicesCsv = string.IsNullOrWhiteSpace(req.EnabledServicesCsv) ? account.EnabledServicesCsv : req.EnabledServicesCsv.Trim().ToLowerInvariant();
        account.CustomSmsBaseUrl = req.CustomSmsBaseUrl?.Trim();
        account.CustomAuthBaseUrl = req.CustomAuthBaseUrl?.Trim();
        account.IsActive = req.IsActive;
        account.DailySmsLimit = Math.Max(1, req.DailySmsLimit);
        account.MonthlySmsLimit = Math.Max(1, req.MonthlySmsLimit);
        account.MaxRecipientsPerBatch = Math.Clamp(req.MaxRecipientsPerBatch, 1, 100000);

        await db.Accounts.UpdateAsync(account, ct);
        await audit.WriteAsync(user.Id, user.Username, "ACCOUNT_UPDATED", "NetGsmAccount", account.Id.ToString("D"), account.Id, HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.Items["CorrelationId"]?.ToString() ?? "", true, null, $"Env={account.Environment}, Active={account.IsActive}", ct);
        return Ok(new { success = true, account = ToSafeDto(account) });
    }

    [HttpPost("{id:guid}/test-connection")]
    public async Task<IActionResult> TestConnection(Guid id, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.AccountsRead);
        var user = await LoadCurrentUserAsync(ct);
        UserAccessGuard.EnsureAccountAccess(user, id);

        var account = await db.Accounts.FindAsync(id, ct)
            ?? throw new NetGsmException(NetGsmErrorCodes.FileNotFound, "NetGSM account not found.");

        var sdk = clientFactory.CreateForAccount(account);
        try
        {
            var balance = await sdk.Balance.GetBalanceAsync(stip: 3, cancellationToken: ct);
            var senders = await sdk.Sms.ListSendersAsync(ct);

            var creditItem = balance.Balance.FirstOrDefault(b => b.BalanceName.Contains("Kredi", StringComparison.OrdinalIgnoreCase));
            account.LastKnownCreditBalance = creditItem?.Amount;
            account.LastHealthCheckUtc = DateTimeOffset.UtcNow;
            account.LastHealthStatus = "Healthy";
            account.LastErrorSummary = null;
            await db.Accounts.UpdateAsync(account, ct);

            return Ok(new
            {
                success = true,
                status = "Healthy",
                environment = account.Environment.ToString(),
                balance = balance.Balance,
                senders = senders.Senders
            });
        }
        catch (NetGsmException ex)
        {
            account.LastHealthCheckUtc = DateTimeOffset.UtcNow;
            account.LastHealthStatus = "Unhealthy";
            account.LastErrorSummary = $"{ex.ErrorCode}: {ex.UserMessageEn}";
            await db.Accounts.UpdateAsync(account, CancellationToken.None);
            throw;
        }
    }

    [HttpGet("{id:guid}/balance")]
    public async Task<IActionResult> GetBalance(Guid id, [FromQuery] int stip = 3, [FromQuery] string? service = null, CancellationToken ct = default)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.AccountsRead);
        var user = await LoadCurrentUserAsync(ct);
        UserAccessGuard.EnsureAccountAccess(user, id);

        var account = await db.Accounts.FindAsync(id, ct)
            ?? throw new NetGsmException(NetGsmErrorCodes.FileNotFound, "NetGSM account not found.");

        var sdk = clientFactory.CreateForAccount(account);
        var balance = await sdk.Balance.GetBalanceAsync(stip, service, ct);
        return Ok(new { success = true, balance = balance.Balance });
    }

    [HttpGet("{id:guid}/senders")]
    public async Task<IActionResult> ListSenders(Guid id, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.AccountsRead);
        var user = await LoadCurrentUserAsync(ct);
        UserAccessGuard.EnsureAccountAccess(user, id);

        var account = await db.Accounts.FindAsync(id, ct)
            ?? throw new NetGsmException(NetGsmErrorCodes.FileNotFound, "NetGSM account not found.");

        var sdk = clientFactory.CreateForAccount(account);
        var senders = await sdk.Sms.ListSendersAsync(ct);
        var def = await sdk.Sms.GetDefaultSenderAsync(ct);
        return Ok(new { success = true, defaultSender = def.Sender, senders = senders.Senders });
    }

    [HttpPut("{id:guid}/default-sender")]
    public async Task<IActionResult> SetDefaultSender(Guid id, [FromBody] Dictionary<string, string> body, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.SmsManage);
        var user = await LoadCurrentUserAsync(ct);
        UserAccessGuard.EnsureAccountAccess(user, id);

        if (!body.TryGetValue("sender", out var sender) || string.IsNullOrWhiteSpace(sender))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "Sender name is required.");
        }

        var account = await db.Accounts.FindAsync(id, ct)
            ?? throw new NetGsmException(NetGsmErrorCodes.FileNotFound, "NetGSM account not found.");

        var sdk = clientFactory.CreateForAccount(account);
        await sdk.Sms.SetDefaultSenderAsync(sender, ct);
        account.DefaultSender = sender.Trim();
        await db.Accounts.UpdateAsync(account, ct);
        return Ok(new { success = true, sender = account.DefaultSender });
    }

    private async Task<PanelUser> LoadCurrentUserAsync(CancellationToken ct)
    {
        var userId = UserAccessGuard.GetUserId(User);
        return await db.Users.FindAsync(userId, ct)
            ?? throw new NetGsmException(NetGsmErrorCodes.AuthInvalidSession);
    }

    private static void ValidateAccountRequest(UpsertAccountRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name) || req.Name.Trim().Length > 120)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "Account name is required (<=120 chars).");
        }
    }

    private static object ToSafeDto(NetGsmAccount a) => new
    {
        a.Id,
        a.Name,
        environment = a.Environment.ToString(),
        a.AllowProductionOperations,
        hasApiKey = !string.IsNullOrEmpty(a.ProtectedApiKey),
        hasCredentials = !string.IsNullOrEmpty(a.ProtectedUsername) && !string.IsNullOrEmpty(a.ProtectedPassword),
        hasNetsippKey = !string.IsNullOrEmpty(a.ProtectedNetsippApiKey),
        a.NetsantralTenant,
        a.DefaultSender,
        a.DefaultIysBrandCode,
        enabledServices = a.EnabledServicesCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        a.IsActive,
        a.DailySmsLimit,
        a.MonthlySmsLimit,
        a.MaxRecipientsPerBatch,
        a.LastKnownCreditBalance,
        a.LastHealthCheckUtc,
        a.LastHealthStatus,
        a.LastErrorSummary,
        a.CreatedAtUtc
    };
}

[ApiController]
[Route("api/admin")]
[Authorize]
public sealed class AdminController(PanelDatabase db, AuditService audit, BackupService backupService) : ControllerBase
{
    [HttpGet("users")]
    public async Task<IActionResult> ListUsers(CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.UsersManage);
        var users = await db.Users.ListAsync(orderBy: "Username", ct: ct);
        return Ok(new
        {
            success = true,
            users = users.Select(u => new
            {
                u.Id,
                u.Username,
                u.Email,
                u.Role,
                u.IsActive,
                u.FailedLoginCount,
                isLocked = u.LockoutUntilUtc.HasValue && u.LockoutUntilUtc.Value > DateTimeOffset.UtcNow,
                u.AssignedAccountIdsCsv,
                u.LastLoginUtc,
                u.CreatedAtUtc
            })
        });
    }

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.UsersManage);
        if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 10)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "Username, email, and a password of >=10 characters are required.");
        }

        if (!PanelRoles.All.Contains(req.Role, StringComparer.OrdinalIgnoreCase))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, $"Unknown role '{req.Role}'.");
        }

        var actorRole = UserAccessGuard.GetRole(User);
        if (req.Role.Equals(PanelRoles.SuperAdmin, StringComparison.OrdinalIgnoreCase) &&
            !actorRole.Equals(PanelRoles.SuperAdmin, StringComparison.OrdinalIgnoreCase))
        {
            throw new NetGsmException(NetGsmErrorCodes.PermInsufficient, "Only SuperAdmin can create SuperAdmin users.");
        }

        var user = new PanelUser
        {
            Username = req.Username.Trim(),
            Email = req.Email.Trim(),
            PasswordHash = PasswordHasher.Hash(req.Password),
            Role = PanelRoles.All.First(r => r.Equals(req.Role, StringComparison.OrdinalIgnoreCase)),
            IsActive = true,
            AssignedAccountIdsCsv = req.AssignedAccountIds is { Count: > 0 } ? string.Join(',', req.AssignedAccountIds) : null
        };

        await db.Users.InsertAsync(user, ct);

        await audit.WriteAsync(UserAccessGuard.GetUserId(User), User.Identity?.Name ?? "admin", "USER_CREATED", "PanelUser", user.Id.ToString("D"), null, HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.Items["CorrelationId"]?.ToString() ?? "", true, null, $"Created {user.Username} ({user.Role})", ct);
        return Created(string.Empty, new { success = true, user = new { user.Id, user.Username, user.Email, user.Role, user.IsActive } });
    }

    [HttpPut("users/{id:guid}")]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.UsersManage);
        var user = await db.Users.FindAsync(id, ct)
            ?? throw new NetGsmException(NetGsmErrorCodes.FileNotFound, "User not found.");

        if (user.Role.Equals(PanelRoles.SuperAdmin, StringComparison.OrdinalIgnoreCase) &&
            !UserAccessGuard.GetRole(User).Equals(PanelRoles.SuperAdmin, StringComparison.OrdinalIgnoreCase))
        {
            throw new NetGsmException(NetGsmErrorCodes.PermInsufficient, "Only SuperAdmin can modify SuperAdmin users.");
        }

        if (!string.IsNullOrWhiteSpace(req.Role))
        {
            if (!PanelRoles.All.Contains(req.Role, StringComparer.OrdinalIgnoreCase))
            {
                throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, $"Unknown role '{req.Role}'.");
            }

            if (req.Role.Equals(PanelRoles.SuperAdmin, StringComparison.OrdinalIgnoreCase) &&
                !UserAccessGuard.GetRole(User).Equals(PanelRoles.SuperAdmin, StringComparison.OrdinalIgnoreCase))
            {
                throw new NetGsmException(NetGsmErrorCodes.PermInsufficient, "Privilege escalation to SuperAdmin blocked.");
            }

            var newRole = PanelRoles.All.First(r => r.Equals(req.Role, StringComparison.OrdinalIgnoreCase));
            if (!newRole.Equals(user.Role, StringComparison.OrdinalIgnoreCase))
            {
                user.TokenVersion++;
            }

            user.Role = newRole;
        }

        if (!string.IsNullOrWhiteSpace(req.Email))
        {
            user.Email = req.Email.Trim();
        }

        if (req.IsActive.HasValue)
        {
            user.IsActive = req.IsActive.Value;
            if (!req.IsActive.Value)
            {
                user.TokenVersion++;
            }
        }

        if (req.AssignedAccountIds is not null)
        {
            user.AssignedAccountIdsCsv = string.Join(',', req.AssignedAccountIds);
        }

        if (req.ResetLockout == true)
        {
            user.FailedLoginCount = 0;
            user.LockoutUntilUtc = null;
        }

        await db.Users.UpdateAsync(user, ct);

        await audit.WriteAsync(UserAccessGuard.GetUserId(User), User.Identity?.Name ?? "admin", "USER_UPDATED", "PanelUser", user.Id.ToString("D"), null, HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.Items["CorrelationId"]?.ToString() ?? "", true, null, $"Updated {user.Username}", ct);
        return Ok(new { success = true });
    }

    [HttpGet("roles")]
    public IActionResult ListRoles()
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.DashboardRead);
        return Ok(new
        {
            success = true,
            roles = PanelRoles.All.Select(r => new { role = r, permissions = PanelPermissions.GetPermissionsForRole(r) })
        });
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings(CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.SettingsManage);
        var list = await db.SystemSettings.ListAsync(orderBy: "[Key]", ct: ct);
        return Ok(new { success = true, settings = list });
    }

    [HttpPost("emergency-stop")]
    public async Task<IActionResult> SetEmergencyStop([FromBody] Dictionary<string, bool> body, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.EmergencyStop);
        var enabled = body.TryGetValue("enabled", out var v) && v;

        var setting = await db.SystemSettings.FindAsync("EmergencySendingStop", ct);
        var isNew = setting is null;
        setting ??= new SystemSetting { Key = "EmergencySendingStop" };
        setting.Value = enabled ? "true" : "false";
        setting.UpdatedAtUtc = DateTimeOffset.UtcNow;
        setting.UpdatedBy = User.Identity?.Name ?? "admin";
        if (isNew)
        {
            await db.SystemSettings.InsertAsync(setting, ct);
        }
        else
        {
            await db.SystemSettings.UpdateAsync(setting, ct);
        }

        await audit.WriteAsync(UserAccessGuard.GetUserId(User), User.Identity?.Name ?? "admin", "EMERGENCY_STOP_TOGGLED", "SystemSetting", "EmergencySendingStop", null, HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.Items["CorrelationId"]?.ToString() ?? "", true, null, $"enabled={enabled}", ct);
        return Ok(new { success = true, emergencySendingStop = enabled });
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs([FromQuery] int page = 0, [FromQuery] int size = 50, [FromQuery] string? action = null, CancellationToken ct = default)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.AuditRead);
        size = Math.Clamp(size, 1, 200);
        page = Math.Max(0, page);

        var filter = new SqlFilter();
        if (!string.IsNullOrWhiteSpace(action))
        {
            filter.And("CHARINDEX(@action, [Action]) > 0", ("@action", action.Trim()));
        }

        var total = await db.AuditLogs.CountAsync(filter, ct);
        var items = await db.AuditLogs.ListAsync(filter, "Id DESC", size, page * size, ct);
        return Ok(new { success = true, total, page, size, items });
    }

    [HttpPost("backup")]
    public async Task<IActionResult> TriggerBackup(CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.SettingsManage);
        var fileName = $"netgsm_panel_backup_{DateTimeOffset.UtcNow:yyyyMMdd_HHmmss}.bak";
        var backup = await backupService.CreateBackupAsync(fileName, ct);

        await audit.WriteAsync(UserAccessGuard.GetUserId(User), User.Identity?.Name ?? "admin", "DATABASE_BACKUP", "Database", fileName, null, HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.Items["CorrelationId"]?.ToString() ?? "", true, null, backup.Verified ? "SQL Server backup verified" : "SQL Server backup created, not verified", ct);
        return Ok(new { success = true, fileName, sizeBytes = backup.SizeBytes, verified = backup.Verified });
    }
}

[ApiController]
[Route("api/errors")]
[Authorize]
public sealed class ErrorCatalogController : ControllerBase
{
    [HttpGet]
    public IActionResult Search([FromQuery] string? q = null, [FromQuery] string? category = null)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.DashboardRead);
        IEnumerable<NetGsmErrorDefinition> items = NetGsmErrorCatalog.All;

        if (!string.IsNullOrWhiteSpace(category))
        {
            items = items.Where(e => e.Category.Equals(category.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            items = items.Where(e =>
                e.Code.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.MessageTr.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.MessageEn.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.ProviderErrorCode.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var result = items.ToList();
        return Ok(new
        {
            success = true,
            total = result.Count,
            categories = NetGsmErrorCatalog.All.Select(e => e.Category).Distinct().OrderBy(c => c).ToList(),
            errors = result
        });
    }
}
