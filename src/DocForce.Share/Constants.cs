namespace DocForce.Share;

public static class Constants
{
    public const string DocPostgresConnectionString = "DocPostgresConnectionString";

    #region User
    public const int UsernameMaxLength = 64;
    public const int UsernameMinLength = 2;
    public const int PasswordMaxLength = 20;
    public const int PasswordMinLength = 2; // пока что как MVP для тестов
    #endregion
    #region Community
    public const int CommunityNameMaxLength = 32;
    public const int CommunityNameMinLength = 4;
    public const int CommunityMaxMembers = 4; // пока что как MVP сделаем только 4
    public const int CommunityMaxRoles = 10; // Как MVP пока что 10
    public const int MaxCommunitiesPerUser = 5; // Как MVP пока что 5
    #endregion
    #region Role
    public const int RoleNameMaxLength = 32;
    public const int RoleNameMinLength = 2;
    #endregion
    #region Permission
    public const int PermissionNameMaxLength = 64;
    #endregion
    #region Pagination
    public const int MinPage = 1;
    public const int MinPageSize = 20;
    public const int MaxPageSize = 100;
    #endregion
    #region Document
    public const int DocumentSlugMaxLength = 32;
    #endregion
    #region VersionDocument
    public const int DocumentVersionTitleMaxLength = 128;
    public const int DocumentVersionTitleMinLength = 1;
    public const int DocumentVersionContentMaxLength = 8000;
    #endregion
    #region Invitation
    public const int DefaultExpiresInDays = 7;
    #endregion

    #region Outbox Constants
    public const int EntityTypeMaxLength = 255;
    public const int EntityIdMaxLength = 255;
    public const int EventTypeMaxLength = 255;
    public const int StatusMaxLength = 32;
    public const int MaxOutboxRetries = 5;
    public const int OutboxBatchSize = 50;
    public const int OutboxProcessingDelayMs = 10_000;
    #endregion
}
