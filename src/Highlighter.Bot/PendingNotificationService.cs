using System.Collections.Concurrent;

namespace Highlighter.Bot;

public interface IPendingNotificationService
{
    Task ScheduleNotificationAsync(ulong userId, ulong channelId, ulong messageId, Func<CancellationToken, Task> notificationAction);
    void CancelNotification(ulong userId, ulong channelId);
}

public class PendingNotificationService : IPendingNotificationService
{
    private readonly ConcurrentDictionary<UserChannel, ConcurrentDictionary<ulong, CancellationTokenSource>> _pendingNotifications = new();

    public async Task ScheduleNotificationAsync(ulong userId, ulong channelId, ulong messageId, Func<CancellationToken, Task> notificationAction)
    {
        
        var cts = new CancellationTokenSource();
        UserChannel userChannel = new(userId, channelId);

        var userNotificationDict = _pendingNotifications.AddOrUpdate(
            userChannel,
            _ => new ConcurrentDictionary<ulong, CancellationTokenSource>([
                new KeyValuePair<ulong, CancellationTokenSource>(messageId, cts)
                ]),
            (_, dict) =>
            {
                dict[messageId] = cts;
                return dict;
            });

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(10), cts.Token);
                await notificationAction(cts.Token);
            }
            catch (OperationCanceledException)
            {
                // Notification was cancelled due to user activity
            }
            finally
            {
                userNotificationDict.TryRemove(messageId, out _);
                cts.Dispose();
            }
        });

        await Task.CompletedTask;
    }

    public void CancelNotification(ulong userId, ulong channelId)
    {
        UserChannel userChannel = new(userId, channelId);
        if (_pendingNotifications.TryRemove(userChannel, out var ctsDict))
        {
            foreach (var cts in ctsDict.Values)
            {
                cts.Cancel();
            }
        }
    }

    private readonly record struct UserChannel(ulong UserId, ulong ChannelId);
}
