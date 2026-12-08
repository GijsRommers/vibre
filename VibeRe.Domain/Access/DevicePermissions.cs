namespace VibeRe.Domain.Access;

[Flags]
public enum DevicePermissions
{
    ServerAccess = 1,
    ManageDevices = 2
}
