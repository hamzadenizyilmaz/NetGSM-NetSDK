namespace NetGSM.Panel.Data;

public static class PanelSchema
{
    public const string Name = "netgsm";
    public const string TextCollation = "Latin1_General_100_BIN2";

    public const string Sql = $"""
        SET XACT_ABORT ON;
        BEGIN TRANSACTION;
        EXEC sp_getapplock @Resource = N'NetGsmPanelSchema', @LockMode = 'Exclusive', @LockTimeout = 60000;

        IF SCHEMA_ID(N'{Name}') IS NULL
            EXEC(N'CREATE SCHEMA [{Name}]');

        IF OBJECT_ID(N'{Name}.Accounts', N'U') IS NULL
        BEGIN
            CREATE TABLE {Name}.[Accounts] (
                [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Accounts] PRIMARY KEY,
                [Name] nvarchar(200) COLLATE {TextCollation} NOT NULL,
                [Environment] int NOT NULL,
                [AllowProductionOperations] bit NOT NULL,
                [ProtectedApiKey] nvarchar(max) NULL,
                [ProtectedUsername] nvarchar(max) NULL,
                [ProtectedPassword] nvarchar(max) NULL,
                [ProtectedNetsippApiKey] nvarchar(max) NULL,
                [NetsantralTenant] nvarchar(max) NULL,
                [DefaultSender] nvarchar(max) NULL,
                [DefaultIysBrandCode] int NULL,
                [EnabledServicesCsv] nvarchar(max) NOT NULL,
                [CustomSmsBaseUrl] nvarchar(max) NULL,
                [CustomAuthBaseUrl] nvarchar(max) NULL,
                [IsActive] bit NOT NULL,
                [DailySmsLimit] int NOT NULL,
                [MonthlySmsLimit] int NOT NULL,
                [MaxRecipientsPerBatch] int NOT NULL,
                [LastKnownCreditBalance] decimal(28, 8) NULL,
                [LastHealthCheckUtc] datetimeoffset(7) NULL,
                [LastHealthStatus] nvarchar(max) NOT NULL,
                [LastErrorSummary] nvarchar(max) NULL,
                [CreatedAtUtc] datetimeoffset(7) NOT NULL,
                [ConcurrencyStamp] uniqueidentifier NOT NULL
            );
            CREATE UNIQUE INDEX [IX_Accounts_Name] ON {Name}.[Accounts] ([Name]);
        END;

        IF OBJECT_ID(N'{Name}.AuditLogs', N'U') IS NULL
        BEGIN
            CREATE TABLE {Name}.[AuditLogs] (
                [Id] bigint IDENTITY(1, 1) NOT NULL CONSTRAINT [PK_AuditLogs] PRIMARY KEY,
                [TimestampUtc] datetimeoffset(7) NOT NULL,
                [UserId] uniqueidentifier NULL,
                [Username] nvarchar(max) NOT NULL,
                [Action] nvarchar(100) COLLATE {TextCollation} NOT NULL,
                [ResourceType] nvarchar(max) NOT NULL,
                [ResourceId] nvarchar(max) NULL,
                [AccountId] uniqueidentifier NULL,
                [IpAddress] nvarchar(max) NULL,
                [CorrelationId] nvarchar(max) NOT NULL,
                [Success] bit NOT NULL,
                [ErrorCode] nvarchar(max) NULL,
                [DetailsMasked] nvarchar(max) NULL
            );
            CREATE INDEX [IX_AuditLogs_AccountId] ON {Name}.[AuditLogs] ([AccountId]);
            CREATE INDEX [IX_AuditLogs_TimestampUtc] ON {Name}.[AuditLogs] ([TimestampUtc]);
            CREATE INDEX [IX_AuditLogs_UserId] ON {Name}.[AuditLogs] ([UserId]);
        END;

        IF OBJECT_ID(N'{Name}.BlacklistEntries', N'U') IS NULL
        BEGIN
            CREATE TABLE {Name}.[BlacklistEntries] (
                [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_BlacklistEntries] PRIMARY KEY,
                [AccountId] uniqueidentifier NOT NULL,
                [PhoneNumber] nvarchar(32) COLLATE {TextCollation} NOT NULL,
                [Reason] nvarchar(max) NULL,
                [CreatedAtUtc] datetimeoffset(7) NOT NULL
            );
            CREATE UNIQUE INDEX [IX_BlacklistEntries_AccountId_PhoneNumber] ON {Name}.[BlacklistEntries] ([AccountId], [PhoneNumber]);
        END;

        IF OBJECT_ID(N'{Name}.SystemSettings', N'U') IS NULL
            CREATE TABLE {Name}.[SystemSettings] (
                [Key] nvarchar(100) COLLATE {TextCollation} NOT NULL CONSTRAINT [PK_SystemSettings] PRIMARY KEY,
                [Value] nvarchar(max) NOT NULL,
                [UpdatedAtUtc] datetimeoffset(7) NOT NULL,
                [UpdatedBy] nvarchar(max) NOT NULL
            );

        IF OBJECT_ID(N'{Name}.Templates', N'U') IS NULL
        BEGIN
            CREATE TABLE {Name}.[Templates] (
                [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Templates] PRIMARY KEY,
                [AccountId] uniqueidentifier NOT NULL,
                [Name] nvarchar(200) COLLATE {TextCollation} NOT NULL,
                [Channel] nvarchar(max) NOT NULL,
                [Content] nvarchar(max) NOT NULL,
                [CreatedAtUtc] datetimeoffset(7) NOT NULL
            );
            CREATE UNIQUE INDEX [IX_Templates_AccountId_Name] ON {Name}.[Templates] ([AccountId], [Name]);
        END;

        IF OBJECT_ID(N'{Name}.Users', N'U') IS NULL
        BEGIN
            CREATE TABLE {Name}.[Users] (
                [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Users] PRIMARY KEY,
                [Username] nvarchar(100) COLLATE {TextCollation} NOT NULL,
                [Email] nvarchar(256) COLLATE {TextCollation} NOT NULL,
                [PasswordHash] nvarchar(max) NOT NULL,
                [Role] nvarchar(32) COLLATE {TextCollation} NOT NULL,
                [IsActive] bit NOT NULL,
                [FailedLoginCount] int NOT NULL,
                [LockoutUntilUtc] datetimeoffset(7) NULL,
                [TokenVersion] int NOT NULL,
                [AssignedAccountIdsCsv] nvarchar(max) NULL,
                [CreatedAtUtc] datetimeoffset(7) NOT NULL,
                [LastLoginUtc] datetimeoffset(7) NULL,
                [ConcurrencyStamp] uniqueidentifier NOT NULL
            );
            CREATE INDEX [IX_Users_Email] ON {Name}.[Users] ([Email]);
            CREATE UNIQUE INDEX [IX_Users_Username] ON {Name}.[Users] ([Username]);
        END;

        IF OBJECT_ID(N'{Name}.WebhookEvents', N'U') IS NULL
        BEGIN
            CREATE TABLE {Name}.[WebhookEvents] (
                [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_WebhookEvents] PRIMARY KEY NONCLUSTERED,
                [AccountId] uniqueidentifier NULL,
                [Source] nvarchar(32) COLLATE {TextCollation} NOT NULL,
                [ExternalEventId] nvarchar(200) COLLATE {TextCollation} NOT NULL,
                [CorrelationId] nvarchar(max) NOT NULL,
                [RelatedJobId] nvarchar(max) NULL,
                [PayloadJson] nvarchar(max) NOT NULL,
                [Status] nvarchar(32) COLLATE {TextCollation} NOT NULL,
                [Attempts] int NOT NULL,
                [LastError] nvarchar(max) NULL,
                [ReceivedAtUtc] datetimeoffset(7) NOT NULL,
                [ProcessedAtUtc] datetimeoffset(7) NULL
            );
            CREATE CLUSTERED INDEX [IX_WebhookEvents_ReceivedAtUtc] ON {Name}.[WebhookEvents] ([ReceivedAtUtc]);
            CREATE UNIQUE INDEX [IX_WebhookEvents_Source_ExternalEventId] ON {Name}.[WebhookEvents] ([Source], [ExternalEventId]);
            CREATE INDEX [IX_WebhookEvents_Status] ON {Name}.[WebhookEvents] ([Status]);
        END;

        IF OBJECT_ID(N'{Name}.Operations', N'U') IS NULL
        BEGIN
            CREATE TABLE {Name}.[Operations] (
                [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_Operations] PRIMARY KEY NONCLUSTERED,
                [AccountId] uniqueidentifier NOT NULL CONSTRAINT [FK_Operations_Accounts_AccountId] REFERENCES {Name}.[Accounts] ([Id]),
                [UserId] uniqueidentifier NOT NULL,
                [Service] nvarchar(32) COLLATE {TextCollation} NOT NULL,
                [Action] nvarchar(max) NOT NULL,
                [ApiVersion] nvarchar(max) NOT NULL,
                [IdempotencyKey] nvarchar(128) COLLATE {TextCollation} NOT NULL,
                [CorrelationId] nvarchar(max) COLLATE {TextCollation} NOT NULL,
                [ProviderJobId] nvarchar(400) COLLATE {TextCollation} NULL,
                [Status] int NOT NULL,
                [RecipientCount] int NOT NULL,
                [AcceptedCount] int NOT NULL,
                [RejectedCount] int NOT NULL,
                [TotalSegments] int NOT NULL,
                [EstimatedUnits] decimal(28, 8) NOT NULL,
                [IsPaidOperation] bit NOT NULL,
                [Environment] int NOT NULL,
                [MaskedTarget] nvarchar(max) COLLATE {TextCollation} NOT NULL,
                [Summary] nvarchar(max) NULL,
                [ErrorCode] nvarchar(max) NULL,
                [ProviderCode] nvarchar(max) NULL,
                [CreatedAtUtc] datetimeoffset(7) NOT NULL,
                [UpdatedAtUtc] datetimeoffset(7) NOT NULL,
                [ConcurrencyStamp] uniqueidentifier NOT NULL
            );
            CREATE CLUSTERED INDEX [IX_Operations_CreatedAtUtc] ON {Name}.[Operations] ([CreatedAtUtc]);
            CREATE UNIQUE INDEX [IX_Operations_AccountId_IdempotencyKey] ON {Name}.[Operations] ([AccountId], [IdempotencyKey]);
            CREATE INDEX [IX_Operations_AccountId_Service_CreatedAtUtc] ON {Name}.[Operations] ([AccountId], [Service], [CreatedAtUtc]);
            CREATE INDEX [IX_Operations_ProviderJobId] ON {Name}.[Operations] ([ProviderJobId]);
        END;

        COMMIT TRANSACTION;
        """;
}
