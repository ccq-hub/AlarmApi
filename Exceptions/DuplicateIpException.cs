namespace AlarmApi.Exceptions;

public class DuplicateIpException : Exception
{
    public DuplicateIpException(string ip, string source) : base($"这个 IP 已经被占用了：{ip}(来自 {source})") { }
}