using System.Runtime.InteropServices;
using System.Security;

namespace AlarmClock;

public sealed class WindowsAlarmScheduler : IAlarmScheduler
{
  private const int CreateOrUpdate = 6;
  private const int TaskTriggerTime = 1;
  private const int TaskTriggerDaily = 2;
  private const int TaskTriggerWeekly = 3;
  private const int TaskActionExecute = 0;
  private const int TaskLogonInteractiveToken = 3;
  private const string TaskNamePrefix = "AlarmClock-";

  public Task ScheduleAsync(Alarm alarm)
  {
    dynamic? service = null;
    try
    {
      var schedulerType = Type.GetTypeFromProgID("Schedule.Service", throwOnError: true)
        ?? throw new InvalidOperationException(LocalizationManager.Instance["WindowsTaskSchedulerUnavailable"]);
      service = Activator.CreateInstance(schedulerType)
        ?? throw new InvalidOperationException(LocalizationManager.Instance["WindowsTaskSchedulerStartFailed"]);
      service.Connect();
      dynamic folder = service.GetFolder("\\");
      dynamic definition = service.NewTask(0);
      definition.RegistrationInfo.Description = string.Format(
        LocalizationManager.Instance.Culture,
        LocalizationManager.Instance["WindowsTaskDescription"],
        alarm.Label);
      definition.Settings.Enabled = true;
      definition.Settings.StartWhenAvailable = true;
      definition.Settings.WakeToRun = true;
      definition.Settings.DisallowStartIfOnBatteries = false;
      definition.Settings.StopIfGoingOnBatteries = false;
      definition.Settings.ExecutionTimeLimit = "PT0S";
      definition.Principal.LogonType = TaskLogonInteractiveToken;

      dynamic trigger = definition.Triggers.Create(GetTriggerType(alarm));
      var next = alarm.GetNextOccurrence(DateTimeOffset.Now).LocalDateTime;
      trigger.StartBoundary = next.ToString("yyyy-MM-dd'T'HH:mm:ss");
      if (alarm.RepeatDays.Count > 0 && alarm.RepeatDays.Count < 7)
      {
        var days = alarm.RepeatDays.Aggregate(0, (mask, day) => mask | (1 << (int)day));
        trigger.DaysOfWeek = days;
        trigger.WeeksInterval = 1;
      }

      dynamic action = definition.Actions.Create(TaskActionExecute);
      action.Path = Environment.ProcessPath
        ?? throw new InvalidOperationException(LocalizationManager.Instance["WindowsExecutableUnavailable"]);
      action.Arguments = $"--alarm \"{alarm.Id}\"";
      action.WorkingDirectory = AppContext.BaseDirectory;
      folder.RegisterTaskDefinition(
        GetTaskName(alarm.Id),
        definition,
        CreateOrUpdate,
        null,
        null,
        TaskLogonInteractiveToken,
        null);
    }
    catch (COMException ex)
    {
      throw new InvalidOperationException(
        string.Format(LocalizationManager.Instance.Culture, LocalizationManager.Instance["WindowsScheduleFailed"], ex.Message),
        ex);
    }
    catch (SecurityException ex)
    {
      throw new InvalidOperationException(
        string.Format(LocalizationManager.Instance.Culture, LocalizationManager.Instance["WindowsScheduleDenied"], ex.Message),
        ex);
    }
    finally
    {
      if (service is not null && Marshal.IsComObject(service))
        Marshal.FinalReleaseComObject(service);
    }

    return Task.CompletedTask;
  }

  public Task CancelAsync(Guid alarmId)
  {
    dynamic? service = null;
    try
    {
      var schedulerType = Type.GetTypeFromProgID("Schedule.Service", throwOnError: true)
        ?? throw new InvalidOperationException(LocalizationManager.Instance["WindowsTaskSchedulerUnavailable"]);
      service = Activator.CreateInstance(schedulerType)
        ?? throw new InvalidOperationException(LocalizationManager.Instance["WindowsTaskSchedulerStartFailed"]);
      service.Connect();
      dynamic folder = service.GetFolder("\\");
      folder.DeleteTask(GetTaskName(alarmId), 0);
    }
    catch (COMException ex) when ((uint)ex.HResult is 0x80070002 or 0x8004130F)
    {
      // The task may not exist when an alarm was already disabled.
    }
    catch (COMException ex)
    {
      throw new InvalidOperationException(
        string.Format(LocalizationManager.Instance.Culture, LocalizationManager.Instance["WindowsDeleteFailed"], ex.Message),
        ex);
    }
    finally
    {
      if (service is not null && Marshal.IsComObject(service))
        Marshal.FinalReleaseComObject(service);
    }

    return Task.CompletedTask;
  }

  private static int GetTriggerType(Alarm alarm) => alarm.RepeatDays.Count switch
  {
    0 => TaskTriggerTime,
    7 => TaskTriggerDaily,
    _ => TaskTriggerWeekly
  };

  private static string GetTaskName(Guid alarmId) => $"{TaskNamePrefix}{alarmId:N}";
}
