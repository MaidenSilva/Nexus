namespace Nexus.Core.Connectors;

public interface IDeviceConnector
{
    string Id { get; }
    string Name { get; }
    Task<bool> CanHandleAsync(string ipAddress);
}

public interface IDeviceOperator
{
    Task<bool> ChangeIpAsync(string currentIp, string newIp, string user, string pass);
    Task<bool> RestartAsync(string ip, string user, string pass);
}
