using GSTM.Data;
using GSTM.Enums;
using GSTM.Hubs;
using GSTM.IService;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace GSTM.WorkerService;

public class ReminderWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IHubContext<ChatHub> _hubContext;

    public ReminderWorker(IServiceProvider serviceProvider, IHubContext<ChatHub> hubContext)
    {
        _serviceProvider = serviceProvider;
        _hubContext = hubContext;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                var tasks = await context.Tasks
                    .Include(t => t.Group)
                    .Where(t => t.Deadline <= DateTime.Now.AddHours(48) &&
                                t.Deadline > DateTime.Now &&
                                t.Status != AppTaskStatus.Done)
                    .ToListAsync(stoppingToken);

                var processingTasks = tasks.Select(async task =>
                {
                    using var taskScope = _serviceProvider.CreateScope();
                    var scopedContext = taskScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    var notificationService = taskScope.ServiceProvider.GetRequiredService<INotificationService>();

                    var assignedMemberId = task.AssignedMemberId;
                    var taskTitle = task.Title;
                    var deadline = task.Deadline;
                    var groupName = task.Group?.Name ?? "Unknown Group";

                    if (!string.IsNullOrEmpty(assignedMemberId))
                    {
                        var member = await scopedContext.Members.FindAsync(new object[] { assignedMemberId }, stoppingToken);
                        if (member != null)
                        {
                            var userId = member.Email;
                            var message = $"Nhiệm vụ '{taskTitle}' của nhóm '{groupName}' sẽ hết hạn vào {deadline:dd/MM/yyyy HH:mm}. Vui lòng hoàn thành sớm!";

                            Console.WriteLine($"[{DateTime.Now}] Sending to userId: {userId}, Message: {message}");

                            await _hubContext.Clients.User(userId)
                                .SendAsync("ReceiveTaskReminder", message, stoppingToken);

                            await notificationService.AddNotificationAsync(assignedMemberId, message);

                            Console.WriteLine($"[{DateTime.Now}] Saved notification for userId: {userId}, Message: {message}");
                        }
                    }
                });

                await Task.WhenAll(processingTasks);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now}] Error in ReminderWorker: {ex.Message}");
            }

            await Task.Delay(TimeSpan.FromHours(12), stoppingToken);
        }
    }
}