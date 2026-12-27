using System.Security.Claims;
using NetGSM.Panel.Data;
using NetGSM.Sdk.Errors;

namespace NetGSM.Panel.Security;

public static class PanelRoles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Administrator = "Administrator";
    public const string Operator = "Operator";
    public const string ReportingUser = "ReportingUser";
    public const string ReadOnlyUser = "ReadOnlyUser";

    public static readonly IReadOnlyList<string> All =
    [
        SuperAdmin, Administrator, Operator, ReportingUser, ReadOnlyUser
    ];
}

public static class PanelPermissions
{
    public const string DashboardRead = "dashboard.read";
    public const string AccountsRead = "accounts.read";
    public const string AccountsManage = "accounts.manage";
    public const string SmsSend = "sms.send";
    public const string SmsManage = "sms.manage";
    public const string OtpSend = "otp.send";
    public const string WhatsAppSend = "whatsapp.send";
    public const string IysManage = "iys.manage";
    public const string VoiceSend = "voice.send";
    public const string FaxSend = "fax.send";
    public const string CallRead = "call.read";
    public const string CallManage = "call.manage";
    public const string ReportsRead = "reports.read";
    public const string ReportsExport = "reports.export";
    public const string WebhooksManage = "webhooks.manage";
    public const string UsersManage = "users.manage";
    public const string AuditRead = "audit.read";
    public const string SettingsManage = "settings.manage";
    public const string EmergencyStop = "system.emergency_stop";

    private static readonly Dictionary<string, HashSet<string>> RoleMap = new(StringComparer.OrdinalIgnoreCase)
    {
        [PanelRoles.SuperAdmin] =
        [
            DashboardRead, AccountsRead, AccountsManage, SmsSend, SmsManage, OtpSend,
            WhatsAppSend, IysManage, VoiceSend, FaxSend, CallRead, CallManage,
            ReportsRead, ReportsExport, WebhooksManage, UsersManage, AuditRead, SettingsManage, EmergencyStop
        ],
        [PanelRoles.Administrator] =
        [
            DashboardRead, AccountsRead, AccountsManage, SmsSend, SmsManage, OtpSend,
            WhatsAppSend, IysManage, VoiceSend, FaxSend, CallRead, CallManage,
            ReportsRead, ReportsExport, WebhooksManage, UsersManage, AuditRead, SettingsManage, EmergencyStop
        ],
        [PanelRoles.Operator] =
        [
            DashboardRead, AccountsRead, SmsSend, SmsManage, OtpSend,
            WhatsAppSend, IysManage, VoiceSend, FaxSend, CallRead, CallManage, ReportsRead
        ],
        [PanelRoles.ReportingUser] =
        [
            DashboardRead, AccountsRead, CallRead, ReportsRead, ReportsExport
        ],
        [PanelRoles.ReadOnlyUser] =
        [
            DashboardRead, AccountsRead, CallRead, ReportsRead
        ]
    };

    public static IReadOnlyCollection<string> GetPermissionsForRole(string role)
        => RoleMap.TryGetValue(role, out var perms) ? perms : [];

    public static bool RoleHasPermission(string role, string permission)
        => RoleMap.TryGetValue(role, out var perms) && perms.Contains(permission);
}

public static class UserAccessGuard
{
    public static Guid GetUserId(ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(raw, out var id))
        {
            throw new NetGsmException(NetGsmErrorCodes.AuthInvalidSession, "Missing user identity claim.");
        }

        return id;
    }

    public static string GetRole(ClaimsPrincipal principal)
        => principal.FindFirstValue(ClaimTypes.Role) ?? PanelRoles.ReadOnlyUser;

    public static void EnsurePermission(ClaimsPrincipal principal, string permission)
    {
        var role = GetRole(principal);
        if (!PanelPermissions.RoleHasPermission(role, permission))
        {
            throw new NetGsmException(NetGsmErrorCodes.PermInsufficient, $"Role '{role}' lacks permission '{permission}'.");
        }
    }

    public static HashSet<Guid>? GetAllowedAccountIds(PanelUser user)
    {
        if (string.Equals(user.Role, PanelRoles.SuperAdmin, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(user.AssignedAccountIdsCsv))
        {
            return [];
        }

        var set = new HashSet<Guid>();
        foreach (var part in user.AssignedAccountIdsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Guid.TryParse(part, out var guid))
            {
                set.Add(guid);
            }
        }

        return set;
    }

    public static void EnsureAccountAccess(PanelUser user, Guid accountId)
    {
        var allowed = GetAllowedAccountIds(user);
        if (allowed is not null && !allowed.Contains(accountId))
        {
            throw new NetGsmException(
                NetGsmErrorCodes.PermAccountIsolationViolation,
                $"User '{user.Username}' is not authorized to access NetGSM account '{accountId}'.");
        }
    }
}
