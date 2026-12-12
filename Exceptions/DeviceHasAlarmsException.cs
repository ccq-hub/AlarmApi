namespace AlarmApi.Exceptions;

public class DeviceHasAlarmsException : Exception
{
    public DeviceHasAlarmsException(string message) : base(message) { }
}