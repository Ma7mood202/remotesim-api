namespace RemoteSim.Api.Data;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Pilot = "Pilot";

    public static readonly string[] All = [Admin, Pilot];
}

public static class Policies
{
    public const string Admin = "AdminOnly";
}
