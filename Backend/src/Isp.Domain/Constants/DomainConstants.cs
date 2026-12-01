namespace Isp.Domain.Constants;

public static class RoleNames
{
    public const string Admin = "ADMIN";
    public const string Gestor = "GESTOR";
    public const string Cajero = "CAJERO";

    public const string AdminOrGestor = Admin + "," + Gestor;
}

public static class UserStatusCodes
{
    public const string Active = "ACT";
    public const string Inactive = "INA";
    public const string Pending = "PEN";
    public const string Blocked = "BLO";
}

public static class ContractStatusCodes
{
    public const string Active = "VIG";
    public const string Substituted = "SUS";
    public const string Renewed = "REN";
    public const string Cancelled = "CAN";

    public static readonly IReadOnlyCollection<string> Operable = [Active, Renewed];
}

public static class AttentionStatusCodes
{
    public const string Pending = "PEN";
    public const string InProgress = "EAT";
    public const string Attended = "ATE";
    public const string Cancelled = "CAN";
}

public static class BusinessLimits
{
    public const int MaxFailedLoginAttempts = 3;
    public const int MaxCashiersPerCash = 2;
    public const int ContractTermMonths = 12;
}
