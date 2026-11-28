namespace AlarmClock;

public interface IAlarmScheduler
{
  Task ScheduleAsync(Alarm alarm);
  Task CancelAsync(Guid alarmId);
}
