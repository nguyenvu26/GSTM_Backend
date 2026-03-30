using GSTM.Constants;
using GSTM.Dtos;
using GSTM.Enums;
using GSTM.Hubs;
using GSTM.IRepository;
using GSTM.IService;
using GSTM.Models;
using GSTM.Requests;
using GSTM.Response;
using GSTM.Utilities;
using Microsoft.AspNetCore.SignalR;
using System.Reflection.Emit;
using System.Text.Json;

namespace GSTM.Service
{
    public class TaskService : ITaskService
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IGroupRepository _groupRepository;
        private readonly IMemberRepository _memberRepository;
        private readonly IHubContext<ChatHub> _hubContext;
        private readonly IConfiguration _configuration;
        private readonly HashSet<string> _notifiedTasks = new HashSet<string>();
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly INotificationService _notificationService;

        public TaskService(ITaskRepository taskRepository, IGroupRepository groupRepository, IMemberRepository memberRepository, IHubContext<ChatHub> hubContext, IConfiguration configuration, IHttpContextAccessor httpContextAccessor, INotificationService notificationService)
        {
            _taskRepository = taskRepository;
            _groupRepository = groupRepository;
            _memberRepository = memberRepository;
            _hubContext = hubContext;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _notificationService = notificationService;
        }

        public async Task<ApiResponse<TaskDto>> CreateTaskAsync(TaskRequest request, string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Title) || request.Deadline < DateTime.Now)
                    return ApiResponse<TaskDto>.Fail(ErrorMessage.TaskDeadlineInvalid);

                var group = await _groupRepository.GetGroupByIdAsync(request.GroupId);
                if (group == null)
                    return ApiResponse<TaskDto>.Fail(ErrorMessage.GroupNotFound);

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<TaskDto>.Fail(ErrorMessage.Unauthorized);

                if (!await _groupRepository.IsMemberInGroupAsync(request.GroupId, member.MemberId))
                    return ApiResponse<TaskDto>.Fail(ErrorMessage.Unauthorized);

                var isLeader = await _groupRepository.IsLeaderAsync(request.GroupId, member.MemberId);
                if (!isLeader)
                    return ApiResponse<TaskDto>.Fail("Chỉ Leader mới có thể tạo task.");

                if (request.AssignedMemberId != null)
                {
                    var assignedMember = await _memberRepository.GetMemberByIdAsync(request.AssignedMemberId);
                    if (assignedMember == null || !await _groupRepository.IsMemberInGroupAsync(request.GroupId, request.AssignedMemberId))
                        return ApiResponse<TaskDto>.Fail(ErrorMessage.MemberNotFound);
                }

                if (request.AssignedMemberId != null && string.IsNullOrEmpty(request.ReviewerId))
                    return ApiResponse<TaskDto>.Fail("Reviewer là bắt buộc nếu có AssignedMember.");

                if (!string.IsNullOrEmpty(request.ReviewerId))
                {
                    var reviewer = await _memberRepository.GetMemberByIdAsync(request.ReviewerId);
                    if (reviewer == null || !await _groupRepository.IsMemberInGroupAsync(request.GroupId, request.ReviewerId))
                        return ApiResponse<TaskDto>.Fail("Reviewer không tồn tại hoặc không thuộc nhóm.");
                }

                var task = new AppTask
                {
                    Title = request.Title,
                    Description = request.Description,
                    Deadline = request.Deadline,
                    Status = AppTaskStatus.ToDo,
                    TaskType = request.TaskType,
                    GroupId = request.GroupId,
                    AssignedMemberId = request.AssignedMemberId,
                    ReviewerId = request.ReviewerId,
                    Attachments = request.Attachments,
                    IsContainer = !request.IsContainer,
                    IsDocumentRequired = request.IsDocumentRequired,
                    Progress = 0,
                    RepositoryUrl = request.RepositoryUrl
                };

                await _taskRepository.AddTaskAsync(task);

                if (task.AssignedMemberId != null)
                {
                    var assignedMember = await _memberRepository.GetMemberByIdAsync(task.AssignedMemberId);
                    if (assignedMember != null)
                    {
                        string taskKey = $"Create_{task.TaskId}_{task.Deadline.Ticks}";
                        if (!_notifiedTasks.Contains(taskKey))
                        {
                            string message = $"You have received new task: '{task.Title}' (Deadline: {task.Deadline:dd/MM/yyyy HH:mm})";
                            await _notificationService.AddNotificationAsync(assignedMember.MemberId, message);
                            await _hubContext.Clients.User(assignedMember.Email).SendAsync("ReceiveTaskReminder", message);
                            _notifiedTasks.Add(taskKey);
                            Console.WriteLine($"[TaskService] Sent task reminder to user {assignedMember.MemberId}, TaskId: {task.TaskId}, Message: {message}");
                        }
                    }
                }

                return ApiResponse<TaskDto>.Ok(task.ToDto());
            }
            catch (Exception ex)
            {
                return ApiResponse<TaskDto>.Fail("Đã xảy ra lỗi trong quá trình tạo task"); ;
            }
        }

        public async Task<ApiResponse<TaskDto>> UpdateTaskAsync(string taskId, TaskRequest request, string userId)
        {
            try
            {
                var task = await _taskRepository.GetTaskByIdAsync(taskId);
                if (task == null)
                    return ApiResponse<TaskDto>.Fail(ErrorMessage.TaskNotFound);

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<TaskDto>.Fail(ErrorMessage.Unauthorized);

                if (!await _groupRepository.IsMemberInGroupAsync(task.GroupId, member.MemberId))
                    return ApiResponse<TaskDto>.Fail(ErrorMessage.Unauthorized);

                if (request.Deadline != task.Deadline)
                {
                    if (request.Deadline < DateTime.Now)
                    {
                        return ApiResponse<TaskDto>.Fail("Hạn chót mới không thể là ngày trong quá khứ.");
                    }
                    if (task.Deadline < DateTime.Now && task.Status == AppTaskStatus.Done)
                    {
                        return ApiResponse<TaskDto>.Fail("Không thể thay đổi hạn chót của task đã hoàn thành và quá hạn.");
                    }
                }

                var group = await _groupRepository.GetGroupByIdAsync(request.GroupId);
                if (group == null)
                    return ApiResponse<TaskDto>.Fail(ErrorMessage.GroupNotFound);

                if (request.AssignedMemberId != null)
                {
                    var assignedMember = await _memberRepository.GetMemberByIdAsync(request.AssignedMemberId);
                    if (assignedMember == null || !await _groupRepository.IsMemberInGroupAsync(request.GroupId, request.AssignedMemberId))
                        return ApiResponse<TaskDto>.Fail(ErrorMessage.MemberNotFound);
                }

                if (request.AssignedMemberId != null && string.IsNullOrEmpty(request.ReviewerId))
                    return ApiResponse<TaskDto>.Fail("Reviewer là bắt buộc nếu có AssignedMember.");

                if (!string.IsNullOrEmpty(request.ReviewerId))
                {
                    var reviewer = await _memberRepository.GetMemberByIdAsync(request.ReviewerId);
                    if (reviewer == null || !await _groupRepository.IsMemberInGroupAsync(request.GroupId, request.ReviewerId))
                        return ApiResponse<TaskDto>.Fail("Reviewer không tồn tại hoặc không thuộc nhóm.");
                }

                task.Title = request.Title;
                task.Description = request.Description;
                task.Deadline = request.Deadline;
                task.GroupId = request.GroupId;
                task.Status = request.Status;
                task.TaskType = request.TaskType;
                task.AssignedMemberId = request.AssignedMemberId;
                task.ReviewerId = request.ReviewerId;
                task.Attachments = request.Attachments ?? task.Attachments;
                task.RepositoryUrl = request.RepositoryUrl;

                await _taskRepository.UpdateTaskAsync(task);
                return ApiResponse<TaskDto>.Ok(task.ToDto());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UpdateTaskAsync Error: {ex.Message}");
                return ApiResponse<TaskDto>.Fail("Đã xảy ra lỗi trong quá trình cập nhật task");
            }
        }

        public async Task<ApiResponse<bool>> DeleteTaskAsync(string taskId, string userId)
        {
            try
            {
                var task = await _taskRepository.GetTaskByIdAsync(taskId);
                if (task == null)
                    return ApiResponse<bool>.Fail(ErrorMessage.TaskNotFound);

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<bool>.Fail(ErrorMessage.Unauthorized);

                if (!await _groupRepository.IsMemberInGroupAsync(task.GroupId, member.MemberId))
                    return ApiResponse<bool>.Fail(ErrorMessage.Unauthorized);

                var isLeader = await _groupRepository.IsLeaderAsync(task.GroupId, member.MemberId);
                if (!isLeader)
                    return ApiResponse<bool>.Fail("Chỉ Leader mới có thể xóa task.");

                await _taskRepository.DeleteTaskAsync(taskId);
                return ApiResponse<bool>.Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"DeleteTaskAsync Error: {ex.Message}");
                return ApiResponse<bool>.Fail("Đã xảy ra lỗi trong quá trình xóa task");
            }
        }

        public async Task<ApiResponse<TaskDto>> GetTaskByIdAsync(string taskId, string userId)
        {
            try
            {
                var task = await _taskRepository.GetTaskByIdAsync(taskId);
                if (task == null)
                    return ApiResponse<TaskDto>.Fail("Task không tồn tại.");

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<TaskDto>.Fail(ErrorMessage.Unauthorized);

                if (!await _groupRepository.IsMemberInGroupAsync(task.GroupId, member.MemberId))
                    return ApiResponse<TaskDto>.Fail(ErrorMessage.Unauthorized);

                return ApiResponse<TaskDto>.Ok(task.ToDto());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetTaskByIdAsync Error: {ex.Message}");
                return ApiResponse<TaskDto>.Fail("Đã xảy ra lỗi trong quá trình lấy task");
            }
        }

        public async Task<ApiResponse<List<TaskDto>>> GetTasksByGroupAsync(string groupId, string userId)
        {
            try
            {
                var group = await _groupRepository.GetGroupByIdAsync(groupId);
                if (group == null)
                    return ApiResponse<List<TaskDto>>.Fail(ErrorMessage.GroupNotFound);

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<List<TaskDto>>.Fail(ErrorMessage.Unauthorized);

                if (!await _groupRepository.IsMemberInGroupAsync(groupId, member.MemberId))
                    return ApiResponse<List<TaskDto>>.Fail(ErrorMessage.Unauthorized);

                var tasks = await _taskRepository.GetTasksByGroupAsync(groupId);
                var taskDtos = tasks.ConvertAll(t => t.ToDto());
                return ApiResponse<List<TaskDto>>.Ok(taskDtos);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetTasksByGroupAsync Error: {ex.Message}");
                return ApiResponse<List<TaskDto>>.Fail("Đã xảy ra lỗi trong quá trình lấy danh sách task");
            }
        }

        public async Task<ApiResponse<PagedResult<TaskDto>>> GetTasksByGroupAsync(string groupId, string userId, TaskFilterRequest filter)
        {
            try
            {
                var group = await _groupRepository.GetGroupByIdAsync(groupId);
                if (group == null)
                    return ApiResponse<PagedResult<TaskDto>>.Fail(ErrorMessage.GroupNotFound);

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<PagedResult<TaskDto>>.Fail(ErrorMessage.Unauthorized);

                if (!await _groupRepository.IsMemberInGroupAsync(groupId, member.MemberId))
                    return ApiResponse<PagedResult<TaskDto>>.Fail(ErrorMessage.Unauthorized);

                var tasks = await _taskRepository.GetTasksByGroupAsync(groupId, filter);
                var taskDtos = tasks.ConvertAll(t => t.ToDto());

                var totalRecords = taskDtos.Count;
                var pagedTasks = taskDtos
                    .Skip((filter.PageNumber - 1) * filter.PageSize)
                    .Take(filter.PageSize)
                    .ToList();

                var pagedResult = new PagedResult<TaskDto>
                {
                    Items = pagedTasks,
                    TotalRecords = totalRecords,
                    PageNumber = filter.PageNumber,
                    PageSize = filter.PageSize
                };

                return ApiResponse<PagedResult<TaskDto>>.Ok(pagedResult);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetTasksByGroupAsync Error: {ex.Message}");
                return ApiResponse<PagedResult<TaskDto>>.Fail("Đã xảy ra lỗi trong quá trình lấy danh sách task");
            }
        }

        // Manage Subtask
        public async Task<ApiResponse<SubtaskDto>> CreateSubtaskAsync(string taskId, SubtaskRequest request, string userId)
        {
            try
            {
                var task = await _taskRepository.GetTaskByIdAsync(taskId);
                if (task == null)
                    return ApiResponse<SubtaskDto>.Fail("Task không tồn tại.");

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<SubtaskDto>.Fail(ErrorMessage.Unauthorized);

                if (!await _groupRepository.IsMemberInGroupAsync(task.GroupId, member.MemberId))
                    return ApiResponse<SubtaskDto>.Fail(ErrorMessage.Unauthorized);

                //var isLeader = await _groupRepository.IsLeaderAsync(task.GroupId, member.MemberId);
                //if (!isLeader)
                //    return ApiResponse<SubtaskDto>.Fail("Chỉ Leader mới có thể tạo subtask.");

                if (string.IsNullOrWhiteSpace(request.Title))
                    return ApiResponse<SubtaskDto>.Fail("Tiêu đề subtask là bắt buộc.");

                if (request.AssignedMemberId != null)
                {
                    var assignedMember = await _memberRepository.GetMemberByIdAsync(request.AssignedMemberId);
                    if (assignedMember == null || !await _groupRepository.IsMemberInGroupAsync(task.GroupId, request.AssignedMemberId))
                        return ApiResponse<SubtaskDto>.Fail(ErrorMessage.MemberNotFound);
                }

                if (request.AssignedMemberId != null && string.IsNullOrEmpty(request.ReviewerId))
                    return ApiResponse<SubtaskDto>.Fail("Reviewer là bắt buộc nếu có AssignedMember.");

                if (!string.IsNullOrEmpty(request.ReviewerId))
                {
                    var reviewer = await _memberRepository.GetMemberByIdAsync(request.ReviewerId);
                    if (reviewer == null || !await _groupRepository.IsMemberInGroupAsync(task.GroupId, request.ReviewerId))
                        return ApiResponse<SubtaskDto>.Fail("Reviewer không tồn tại hoặc không thuộc nhóm.");
                }

                var subtask = new Subtask
                {
                    TaskId = taskId,
                    Title = request.Title,
                    Description = request.Description,
                    Status = AppTaskStatus.ToDo,
                    TaskType = task.TaskType,
                    AssignedMemberId = task.AssignedMemberId,
                    ReviewerId = task.ReviewerId,
                    Attachments = request.Attachments,
                    Progress = 0,
                    ReviewStatus = ReviewStatus.None,
                    IsDocumentRequired = request.IsDocumentRequired,
                    RepositoryUrl = request.RepositoryUrl
                };

                await _taskRepository.AddSubtaskAsync(subtask);
                await UpdateTaskProgress(taskId);

                if (subtask.AssignedMemberId != null)
                {
                    var assignedMember = await _memberRepository.GetMemberByIdAsync(subtask.AssignedMemberId);
                    if (assignedMember != null)
                    {
                        string subtaskKey = $"Create_{subtask.SubtaskId}_{DateTime.UtcNow.Ticks}";
                        if (!_notifiedTasks.Contains(subtaskKey))
                        {
                            string message = $"Bạn được giao subtask mới: '{subtask.Title}' trong task '{task.Title}'";

                            await _notificationService.AddNotificationAsync(assignedMember.MemberId, message);
                            await _hubContext.Clients.User(assignedMember.Email).SendAsync("ReceiveTaskReminder", message);
                            _notifiedTasks.Add(subtaskKey);
                            Console.WriteLine($"[TaskService] Gửi thông báo subtask tới user {assignedMember.MemberId}, SubtaskId: {subtask.SubtaskId}, Message: {message}");
                        }
                    }
                }

                return ApiResponse<SubtaskDto>.Ok(subtask.ToDto());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"CreateSubtaskAsync Error: {ex.Message}");
                return ApiResponse<SubtaskDto>.Fail("Đã xảy ra lỗi trong quá trình tạo subtask");
            }
        }

        public async Task<ApiResponse<SubtaskDto>> GetSubtaskByIdAsync(string taskId, string subtaskId, string userId)
        {
            try
            {
                var subtask = await _taskRepository.GetSubtaskByIdAsync(subtaskId);
                if (subtask == null || subtask.TaskId != taskId)
                    return ApiResponse<SubtaskDto>.Fail("Subtask không tồn tại hoặc không thuộc task.");

                var task = await _taskRepository.GetTaskByIdAsync(taskId);
                if (task == null)
                    return ApiResponse<SubtaskDto>.Fail("Task không tồn tại.");

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<SubtaskDto>.Fail(ErrorMessage.Unauthorized);

                if (!await _groupRepository.IsMemberInGroupAsync(task.GroupId, member.MemberId))
                    return ApiResponse<SubtaskDto>.Fail(ErrorMessage.Unauthorized);

                return ApiResponse<SubtaskDto>.Ok(subtask.ToDto());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetSubtaskByIdAsync Error: {ex.Message}");
                return ApiResponse<SubtaskDto>.Fail("Đã xảy ra lỗi trong quá trình lấy chi tiết subtask");
            }
        }


        public async Task<ApiResponse<SubtaskDto>> UpdateSubtaskAsync(string taskId, string subtaskId, SubtaskRequest request, string userId)
        {
            try
            {
                var subtask = await _taskRepository.GetSubtaskByIdAsync(subtaskId);
                if (subtask == null || subtask.TaskId != taskId)
                    return ApiResponse<SubtaskDto>.Fail("Subtask không tồn tại hoặc không thuộc task.");

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<SubtaskDto>.Fail(ErrorMessage.Unauthorized);

                var task = await _taskRepository.GetTaskByIdAsync(taskId);
                if (task == null)
                    return ApiResponse<SubtaskDto>.Fail("Task không tồn tại.");

                if (!await _groupRepository.IsMemberInGroupAsync(task.GroupId, member.MemberId))
                    return ApiResponse<SubtaskDto>.Fail(ErrorMessage.Unauthorized);

                if (request.AssignedMemberId != null)
                {
                    var assignedMember = await _memberRepository.GetMemberByIdAsync(request.AssignedMemberId);
                    if (assignedMember == null || !await _groupRepository.IsMemberInGroupAsync(task.GroupId, request.AssignedMemberId))
                        return ApiResponse<SubtaskDto>.Fail(ErrorMessage.MemberNotFound);
                }

                if (request.AssignedMemberId != null && string.IsNullOrEmpty(request.ReviewerId))
                    return ApiResponse<SubtaskDto>.Fail("Reviewer là bắt buộc nếu có AssignedMember.");

                if (!string.IsNullOrEmpty(request.ReviewerId))
                {
                    var reviewer = await _memberRepository.GetMemberByIdAsync(request.ReviewerId);
                    if (reviewer == null || !await _groupRepository.IsMemberInGroupAsync(task.GroupId, request.ReviewerId))
                        return ApiResponse<SubtaskDto>.Fail("Reviewer không tồn tại hoặc không thuộc nhóm.");
                }

                subtask.Title = request.Title ?? subtask.Title;
                subtask.Description = request.Description ?? subtask.Description;
                subtask.Status = request.Status;
                subtask.TaskType = request.TaskType;
                subtask.AssignedMemberId = request.AssignedMemberId ?? subtask.AssignedMemberId;
                subtask.ReviewerId = request.ReviewerId ?? subtask.ReviewerId;
                subtask.Attachments = request.Attachments ?? subtask.Attachments;
                subtask.Progress = request.Status == AppTaskStatus.Done ? 100 : 0;
                await UpdateTaskProgress(taskId);

                await _taskRepository.UpdateSubtaskAsync(subtask);
                return ApiResponse<SubtaskDto>.Ok(subtask.ToDto());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UpdateSubtaskAsync Error: {ex.Message}");
                return ApiResponse<SubtaskDto>.Fail("Đã xảy ra lỗi trong quá trình cập nhật subtask");
            }
        }

        public async Task<ApiResponse<bool>> DeleteSubtaskAsync(string taskId, string subtaskId, string userId)
        {
            try
            {
                var subtask = await _taskRepository.GetSubtaskByIdAsync(subtaskId);
                if (subtask == null || subtask.TaskId != taskId)
                    return ApiResponse<bool>.Fail("Subtask không tồn tại hoặc không thuộc task.");

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<bool>.Fail(ErrorMessage.Unauthorized);

                var task = await _taskRepository.GetTaskByIdAsync(taskId);
                if (task == null)
                    return ApiResponse<bool>.Fail("Task không tồn tại.");

                if (!await _groupRepository.IsMemberInGroupAsync(task.GroupId, member.MemberId))
                    return ApiResponse<bool>.Fail(ErrorMessage.Unauthorized);

                var isLeader = await _groupRepository.IsLeaderAsync(task.GroupId, member.MemberId);
                if (!isLeader)
                    return ApiResponse<bool>.Fail("Chỉ Leader mới có thể xóa subtask.");

                await _taskRepository.DeleteSubtaskAsync(subtaskId);
                return ApiResponse<bool>.Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"DeleteSubtaskAsync Error: {ex.Message}");
                return ApiResponse<bool>.Fail("Đã xảy ra lỗi trong quá trình xóa subtask");
            }
        }

        public async Task<ApiResponse<List<SubtaskDto>>> GetSubtasksByTaskAsync(string taskId, string userId)
        {
            try
            {
                var task = await _taskRepository.GetTaskByIdAsync(taskId);
                if (task == null)
                    return ApiResponse<List<SubtaskDto>>.Fail("Task không tồn tại.");

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<List<SubtaskDto>>.Fail(ErrorMessage.Unauthorized);

                if (!await _groupRepository.IsMemberInGroupAsync(task.GroupId, member.MemberId))
                    return ApiResponse<List<SubtaskDto>>.Fail(ErrorMessage.Unauthorized);

                var subtasks = await _taskRepository.GetSubtasksByTaskAsync(taskId);
                var subtaskDtos = subtasks.ConvertAll(st => st.ToDto());
                return ApiResponse<List<SubtaskDto>>.Ok(subtaskDtos);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetSubtasksByTaskAsync Error: {ex.Message}");
                return ApiResponse<List<SubtaskDto>>.Fail("Đã xảy ra lỗi trong quá trình lấy danh sách subtask");
            }
        }

        public async Task<ApiResponse<TaskAttachment>> UploadDocUrlForTaskAsync(string taskId, DocUrlRequest request, string userId)
        {
            try
            {
                var task = await _taskRepository.GetTaskByIdAsync(taskId);
                if (task == null)
                    return ApiResponse<TaskAttachment>.Fail("Task not found");

                if (string.IsNullOrWhiteSpace(request.DocUrl))
                    return ApiResponse<TaskAttachment>.Fail("URL doc is required");

                var attachment = new TaskAttachment
                {
                    TaskId = taskId,
                    SubtaskId = null,
                    DocUrl = request.DocUrl,
                    UploadedBy = userId
                };
                await _taskRepository.AddTaskAttachmentAsync(attachment);

                task.Progress = 80;
                task.ReviewStatus = ReviewStatus.Pending;
                task.Status = AppTaskStatus.InProgress;
                await _taskRepository.UpdateTaskAsync(task);

                if (task.IsContainer)
                    await UpdateTaskProgress(taskId);

                await _taskRepository.AddTaskHistoryAsync(new TaskHistory
                {
                    TaskId = taskId,
                    SubtaskId = null,
                    Action = TaskAction.DocUpload,
                    Details = JsonSerializer.Serialize(new { DocUrl = request.DocUrl }),
                    CreatedBy = userId
                });

                if (!string.IsNullOrEmpty(task.ReviewerId))
                {
                    string message = $"New doc uploaded for task '{task.Title}'";
                    await _notificationService.AddNotificationAsync(task.ReviewerId, message);
                    await _hubContext.Clients.User(task.ReviewerId).SendAsync("ReceiveTaskNotification",
                        message, taskId, null, DateTime.Now);
                }

                return ApiResponse<TaskAttachment>.Ok(attachment);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UploadDocUrlForTask Error: {ex.Message}");
                return ApiResponse<TaskAttachment>.Fail("Server error");
            }
        }

        public async Task<ApiResponse<TaskAttachment>> UploadDocUrlAsync(string taskId, string subtaskId, DocUrlRequest request, string userId)
        {
            try
            {
                var subtask = await _taskRepository.GetSubtaskByIdAsync(subtaskId);
                if (subtask == null || subtask.TaskId != taskId || subtask.TaskType != TaskType.NonCode)
                    return ApiResponse<TaskAttachment>.Fail("Subtask not found or not Non-Code");

                if (string.IsNullOrWhiteSpace(request.DocUrl))
                    return ApiResponse<TaskAttachment>.Fail("URL doc is required");

                var attachment = new TaskAttachment
                {
                    TaskId = taskId,
                    SubtaskId = subtaskId,
                    DocUrl = request.DocUrl,
                    UploadedBy = userId
                };
                await _taskRepository.AddTaskAttachmentAsync(attachment);

                subtask.Progress = 80;
                subtask.ReviewStatus = ReviewStatus.Pending;
                subtask.Status = AppTaskStatus.InProgress;
                await _taskRepository.UpdateSubtaskAsync(subtask);

                await UpdateTaskProgress(taskId);

                await _taskRepository.AddTaskHistoryAsync(new TaskHistory
                {
                    TaskId = taskId,
                    SubtaskId = subtaskId,
                    Action = TaskAction.DocUpload,
                    Details = JsonSerializer.Serialize(new { DocUrl = request.DocUrl }),
                    CreatedBy = userId
                });

                if (!string.IsNullOrEmpty(subtask.ReviewerId))
                {
                    string message = $"New doc uploaded for subtask '{subtask.Title}'";
                    await _notificationService.AddNotificationAsync(subtask.ReviewerId, message);
                    await _hubContext.Clients.User(subtask.ReviewerId).SendAsync("ReceiveTaskNotification",
                        message, taskId, subtaskId, DateTime.Now);
                }

                return ApiResponse<TaskAttachment>.Ok(attachment);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UploadDocUrl Error: {ex.Message}");
                return ApiResponse<TaskAttachment>.Fail("Server error");
            }
        }

        public async Task<ApiResponse<bool>> ReviewTaskDocumentAsync(string taskId, ReviewRequest request, string userId)
        {
            try
            {
                var task = await _taskRepository.GetTaskByIdAsync(taskId);
                if (task == null || task.ReviewerId != userId || task.TaskType != TaskType.NonCode)
                    return ApiResponse<bool>.Fail("Task not found, not Non-Code, or user is not reviewer");

                task.ReviewStatus = request.IsApproved ? ReviewStatus.Approved : ReviewStatus.Rejected;
                task.Progress = request.IsApproved ? 100 : 30;
                task.Status = request.IsApproved ? AppTaskStatus.Done : AppTaskStatus.ToDo;
                await _taskRepository.UpdateTaskAsync(task);

                await _taskRepository.AddTaskHistoryAsync(new TaskHistory
                {
                    TaskId = taskId,
                    Action = request.IsApproved ? TaskAction.ReviewApproved : TaskAction.ReviewRejected,
                    Details = JsonSerializer.Serialize(new { Comment = request.Comment }),
                    CreatedBy = userId
                });

                if (!string.IsNullOrEmpty(task.AssignedMemberId))
                {
                    string message = request.IsApproved ? $"Task '{task.Title}' approved" : $"Task '{task.Title}' rejected: {request.Comment}";
                    await _notificationService.AddNotificationAsync(task.AssignedMemberId, message);
                    await _hubContext.Clients.User(task.AssignedMemberId).SendAsync("ReceiveTaskNotification",
                        message, taskId, null, DateTime.Now);
                }

                return ApiResponse<bool>.Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ReviewTask Error: {ex.Message}");
                return ApiResponse<bool>.Fail("Server error");
            }
        }

        public async Task<ApiResponse<bool>> ReviewDocAsync(string taskId, string subtaskId, ReviewRequest request, string userId)
        {
            try
            {
                var subtask = await _taskRepository.GetSubtaskByIdAsync(subtaskId);
                if (subtask == null || subtask.TaskId != taskId || subtask.ReviewerId != userId || subtask.TaskType != TaskType.NonCode)
                    return ApiResponse<bool>.Fail("Subtask not found, not Non-Code, or user is not reviewer");

                subtask.ReviewStatus = request.IsApproved ? ReviewStatus.Approved : ReviewStatus.Rejected;
                subtask.Progress = request.IsApproved ? 100 : 30;
                subtask.Status = request.IsApproved ? AppTaskStatus.Done : AppTaskStatus.ToDo;
                await _taskRepository.UpdateSubtaskAsync(subtask);

                await UpdateTaskProgress(taskId);

                await _taskRepository.AddTaskHistoryAsync(new TaskHistory
                {
                    TaskId = taskId,
                    SubtaskId = subtaskId,
                    Action = request.IsApproved ? TaskAction.ReviewApproved : TaskAction.ReviewRejected,
                    Details = JsonSerializer.Serialize(new { Comment = request.Comment }),
                    CreatedBy = userId
                });

                if (!string.IsNullOrEmpty(subtask.AssignedMemberId))
                {
                    string message = request.IsApproved ? $"Subtask '{subtask.Title}' approved" : $"Subtask '{subtask.Title}' rejected: {request.Comment}";
                    await _notificationService.AddNotificationAsync(subtask.AssignedMemberId, message);
                    await _hubContext.Clients.User(subtask.AssignedMemberId).SendAsync("ReceiveTaskNotification",
                        message, taskId, subtaskId, DateTime.Now);
                }

                return ApiResponse<bool>.Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ReviewDoc Error: {ex.Message}");
                return ApiResponse<bool>.Fail("Server error");
            }
        }

        public async Task<ApiResponse<bool>> HandleWebhookAsync(WebhookPayload payload)
        {
            try
            {
                string eventTypeHeader = _httpContextAccessor.HttpContext?.Request.Headers["X-GitHub-Event"].ToString() ?? "unknown";
                payload.EventType = MapEventType(eventTypeHeader, payload.Action, payload.PullRequest);

                Console.WriteLine($"[TaskService] Received payload: {System.Text.Json.JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true })}");
                Console.WriteLine($"[TaskService] X-GitHub-Event Header: {eventTypeHeader}");

                if (payload.EventType == WebhookEventType.Unknown)
                    return ApiResponse<bool>.Ok(true);

                if (!IsValidWebhook(payload))
                    return ApiResponse<bool>.Fail("Invalid webhook");

                var (task, subtask) = await GetTaskOrSubtaskFromPayload(payload);
                if (task == null || (task.TaskType != TaskType.Code && (subtask == null || subtask.TaskType != TaskType.Code)))
                    return ApiResponse<bool>.Fail("Task or subtask not found or not Code");

                int progress;
                ReviewStatus? reviewStatus = null;
                TaskAction action;
                DateTime? createdDate = null;
                string notificationMessage;

                if (subtask != null)
                {
                    switch (payload.EventType)
                    {
                        case WebhookEventType.Push:

                            if (payload.Sender != null && !string.IsNullOrEmpty(payload.Sender.Login))
                            {
                                var memberId = subtask?.AssignedMemberId ?? task.AssignedMemberId;
                                if (!string.IsNullOrEmpty(memberId))
                                {
                                    var member = await _memberRepository.GetMemberByIdAsync(memberId);
                                    if (member != null && string.IsNullOrEmpty(member.GitHubLogin))
                                    {
                                        member.GitHubLogin = payload.Sender.Login;
                                        await _memberRepository.UpdateMemberAsync(member);
                                    }
                                }
                            }

                            if (payload.Commits == null || !payload.Commits.Any())
                                return ApiResponse<bool>.Fail("No commits found in push event.");
                            var validCommits = payload.Commits.Where(c => IsValidCommit(c, task, subtask)).ToList();
                            if (!validCommits.Any())
                                return ApiResponse<bool>.Fail($"No valid commits found for subtask {subtask.SubtaskId}. Ensure commit author is assigned member and message starts with [{subtask.SubtaskId}].");
                            if (subtask.Status == AppTaskStatus.Done)
                                return ApiResponse<bool>.Ok(true);
                            progress = Math.Min(50 + (validCommits.Count * 10), 50);
                            subtask.Status = AppTaskStatus.InProgress;
                            action = TaskAction.Commit;
                            createdDate = validCommits.FirstOrDefault()?.Timestamp;
                            notificationMessage = $"Subtask '{subtask.Title}' updated: {action} - Progress: {progress}%";
                            break;

                        case WebhookEventType.MergeRequestOpen:
                            if (payload.PullRequest == null)
                                return ApiResponse<bool>.Fail("Pull request data is required for MergeRequestOpen");
                            if (payload.Action != "opened")
                                return ApiResponse<bool>.Fail("Invalid action for MergeRequestOpen");
                            if (payload.Sender == null)
                                return ApiResponse<bool>.Fail("Sender data is required for MergeRequestOpen");
                            if (!IsValidAuthor(payload.Sender, subtask.AssignedMemberId))
                                return ApiResponse<bool>.Fail("Merge request must be created by assigned member");
                            progress = 80;
                            reviewStatus = ReviewStatus.Pending;
                            subtask.Status = AppTaskStatus.InProgress;
                            action = TaskAction.MR;
                            createdDate = DateTime.UtcNow;
                            notificationMessage = $"Subtask '{subtask.Title}' updated: {action} - Progress: {progress}%";
                            break;

                        case WebhookEventType.MergeRequestMerged:
                            if (payload.PullRequest == null || !payload.PullRequest.Merged)
                                return ApiResponse<bool>.Fail("Merge request requires manual approval");
                            progress = 100;
                            reviewStatus = ReviewStatus.Approved;
                            subtask.Status = AppTaskStatus.Done;
                            action = TaskAction.Merge;
                            createdDate = DateTime.UtcNow;
                            notificationMessage = $"Subtask '{subtask.Title}' updated: {action} - Progress: {progress}%";
                            break;

                        case WebhookEventType.MergeRequestRejected:
                            if (payload.PullRequest == null)
                                return ApiResponse<bool>.Fail("Pull request data is required for MergeRequestRejected");
                            progress = 30;
                            reviewStatus = ReviewStatus.Rejected;
                            subtask.Status = AppTaskStatus.ToDo;
                            action = TaskAction.ReviewRejected;
                            createdDate = DateTime.UtcNow;
                            notificationMessage = $"Subtask '{subtask.Title}' updated: {action} - Progress: {progress}%";
                            break;

                        case WebhookEventType.MergeRequestReopen:
                            if (payload.PullRequest == null)
                                return ApiResponse<bool>.Fail("Pull request data is required for MergeRequestReopen");
                            if (payload.Action != "reopened")
                                return ApiResponse<bool>.Fail("Invalid action for MergeRequestReopen");
                            if (payload.Sender == null)
                                return ApiResponse<bool>.Fail("Sender data is required for MergeRequestReopen");
                            if (!IsValidAuthor(payload.Sender, subtask.AssignedMemberId))
                                return ApiResponse<bool>.Fail("Merge request must be reopened by assigned member");
                            progress = 80;
                            reviewStatus = ReviewStatus.Pending;
                            subtask.Status = AppTaskStatus.InProgress;
                            action = TaskAction.MRReopen;
                            createdDate = DateTime.UtcNow;
                            notificationMessage = $"Subtask '{subtask.Title}' updated: {action} - Progress: {progress}%";
                            break;

                        default:
                            return ApiResponse<bool>.Ok(true);
                    }

                    subtask.Progress = progress;
                    subtask.ReviewStatus = reviewStatus ?? subtask.ReviewStatus;
                    await _taskRepository.UpdateSubtaskAsync(subtask);

                    await _taskRepository.AddTaskHistoryAsync(new TaskHistory
                    {
                        TaskId = task.TaskId,
                        SubtaskId = subtask.SubtaskId,
                        Action = action,
                        Details = System.Text.Json.JsonSerializer.Serialize(payload),
                        CreatedBy = "System",
                        CreatedDate = createdDate ?? DateTime.UtcNow
                    });

                    await UpdateTaskProgress(task.TaskId);
                    await SendNotificationToUsers(task, notificationMessage, subtask.Status.ToString(), subtask.ReviewStatus.ToString());
                }
                else
                {
                    switch (payload.EventType)
                    {
                        case WebhookEventType.Push:

                            if (payload.Sender != null && !string.IsNullOrEmpty(payload.Sender.Login))
                            {
                                var memberId = subtask?.AssignedMemberId ?? task.AssignedMemberId;
                                if (!string.IsNullOrEmpty(memberId))
                                {
                                    var member = await _memberRepository.GetMemberByIdAsync(memberId);
                                    if (member != null && string.IsNullOrEmpty(member.GitHubLogin))
                                    {
                                        member.GitHubLogin = payload.Sender.Login;
                                        await _memberRepository.UpdateMemberAsync(member);
                                    }
                                }
                            }

                            if (payload.Commits == null || !payload.Commits.Any())
                                return ApiResponse<bool>.Fail("No commits found in push event.");
                            var validCommits = payload.Commits.Where(c => IsValidCommit(c, task, null)).ToList();
                            if (!validCommits.Any())
                                return ApiResponse<bool>.Fail($"No valid commits found for task {task.TaskId}. Ensure commit author is assigned member and message starts with [{task.TaskId}].");
                            if (task.Status == AppTaskStatus.Done)
                                return ApiResponse<bool>.Ok(true);
                            progress = Math.Min(50 + (validCommits.Count * 10), 50);
                            task.Status = AppTaskStatus.InProgress;
                            action = TaskAction.Commit;
                            createdDate = validCommits.FirstOrDefault()?.Timestamp;
                            notificationMessage = $"Task '{task.Title}' updated: {action} - Progress: {progress}%";
                            break;

                        case WebhookEventType.MergeRequestOpen:
                            if (payload.PullRequest == null)
                                return ApiResponse<bool>.Fail("Pull request data is required for MergeRequestOpen");
                            if (payload.Action != "opened")
                                return ApiResponse<bool>.Fail("Invalid action for MergeRequestOpen");
                            if (payload.Sender == null)
                                return ApiResponse<bool>.Fail("Sender data is required for MergeRequestOpen");
                            if (!IsValidAuthor(payload.Sender, task.AssignedMemberId))
                                return ApiResponse<bool>.Fail("Merge request must be created by assigned member");
                            progress = 80;
                            reviewStatus = ReviewStatus.Pending;
                            task.Status = AppTaskStatus.InProgress;
                            action = TaskAction.MR;
                            createdDate = DateTime.UtcNow;
                            notificationMessage = $"Task '{task.Title}' updated: {action} - Progress: {progress}%";
                            break;

                        case WebhookEventType.MergeRequestMerged:
                            if (payload.PullRequest == null || !payload.PullRequest.Merged)
                                return ApiResponse<bool>.Fail("Merge request requires manual approval");
                            progress = 100;
                            reviewStatus = ReviewStatus.Approved;
                            task.Status = AppTaskStatus.Done;
                            action = TaskAction.Merge;
                            createdDate = DateTime.UtcNow;
                            notificationMessage = $"Task '{task.Title}' updated: {action} - Progress: {progress}%";
                            break;

                        case WebhookEventType.MergeRequestRejected:
                            if (payload.PullRequest == null)
                                return ApiResponse<bool>.Fail("Pull request data is required for MergeRequestRejected");
                            progress = 30;
                            reviewStatus = ReviewStatus.Rejected;
                            task.Status = AppTaskStatus.ToDo;
                            action = TaskAction.ReviewRejected;
                            createdDate = DateTime.UtcNow;
                            notificationMessage = $"Task '{task.Title}' updated: {action} - Progress: {progress}%";
                            break;

                        case WebhookEventType.MergeRequestReopen:
                            if (payload.PullRequest == null)
                                return ApiResponse<bool>.Fail("Pull request data is required for MergeRequestReopen");
                            if (payload.Action != "reopened")
                                return ApiResponse<bool>.Fail("Invalid action for MergeRequestReopen");
                            if (payload.Sender == null)
                                return ApiResponse<bool>.Fail("Sender data is required for MergeRequestReopen");
                            if (!IsValidAuthor(payload.Sender, task.AssignedMemberId))
                                return ApiResponse<bool>.Fail("Merge request must be reopened by assigned member");
                            progress = 80;
                            reviewStatus = ReviewStatus.Pending;
                            task.Status = AppTaskStatus.InProgress;
                            action = TaskAction.MRReopen;
                            createdDate = DateTime.UtcNow;
                            notificationMessage = $"Task '{task.Title}' updated: {action} - Progress: {progress}%";
                            break;

                        default:
                            return ApiResponse<bool>.Ok(true);
                    }

                    task.Progress = progress;
                    task.ReviewStatus = reviewStatus ?? task.ReviewStatus;
                    await _taskRepository.UpdateTaskAsync(task);

                    await _taskRepository.AddTaskHistoryAsync(new TaskHistory
                    {
                        TaskId = task.TaskId,
                        Action = action,
                        Details = System.Text.Json.JsonSerializer.Serialize(payload),
                        CreatedBy = "System",
                        CreatedDate = createdDate ?? DateTime.UtcNow
                    });

                    await SendNotificationToUsers(task, notificationMessage, task.Status.ToString(), task.ReviewStatus.ToString());
                }

                return ApiResponse<bool>.Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TaskService] Webhook Error: {ex.Message}");
                return ApiResponse<bool>.Fail("Server error");
            }
        }

        private bool IsValidCommit(Commit commit, AppTask? task, Subtask? subtask)
        {
            if (commit.Author == null || string.IsNullOrEmpty(commit.Author.Email))
                return false;

            string? memberId = subtask?.AssignedMemberId ?? task?.AssignedMemberId;
            bool isValidAuthor = IsValidAuthor(commit.Author, memberId);
            if (!isValidAuthor)
                return false;

            string id = subtask?.SubtaskId ?? task?.TaskId;
            if (string.IsNullOrEmpty(commit.Message) || !commit.Message.Trim().StartsWith($"[{id}]"))
                return false;

            return true;
        }

        private bool IsValidAuthor(object author, string? memberId)
        {
            if (memberId == null) return false;

            var member = _memberRepository.GetMemberByIdAsync(memberId).Result;
            if (member == null || string.IsNullOrEmpty(member.Email)) return false;

            if (author is Author commitAuthor)
            {
                return commitAuthor.Email == member.Email;
            }
            else if (author is Sender sender)
            {
                return sender.Login == member.GitHubLogin;
            }
            return false;
        }

        private async Task<(AppTask?, Subtask?)> GetTaskOrSubtaskFromPayload(WebhookPayload payload)
        {
            string? taskId = null;
            string? subtaskId = null;

            if (payload.EventType == WebhookEventType.Push && payload.Commits != null && payload.Commits.Any())
            {
                var lastCommit = payload.Commits.Last();
                var match = System.Text.RegularExpressions.Regex.Match(lastCommit.Message, @"\[(.*?)\]");
                if (match.Success)
                {
                    string id = match.Groups[1].Value;
                    if (id.StartsWith(AppConstant.SubtaskPrefix))
                        subtaskId = id;
                    else
                        taskId = id;
                }
            }
            else if ((payload.EventType == WebhookEventType.MergeRequestOpen ||
                      payload.EventType == WebhookEventType.MergeRequestMerged ||
                      payload.EventType == WebhookEventType.MergeRequestRejected ||
                      payload.EventType == WebhookEventType.MergeRequestReopen) && payload.PullRequest != null)
            {
                var match = System.Text.RegularExpressions.Regex.Match(payload.PullRequest.Title, @"\[(.*?)\]");
                if (match.Success)
                {
                    string id = match.Groups[1].Value;
                    if (id.StartsWith(AppConstant.SubtaskPrefix))
                        subtaskId = id;
                    else
                        taskId = id;
                }
            }

            if (!string.IsNullOrEmpty(subtaskId))
            {
                var subtask = await _taskRepository.GetSubtaskByIdAsync(subtaskId);
                if (subtask != null && subtask.RepositoryUrl == payload.Repository?.HtmlUrl)
                    return (await _taskRepository.GetTaskByIdAsync(subtask.TaskId), subtask);
            }
            else if (!string.IsNullOrEmpty(taskId))
            {
                var task = await _taskRepository.GetTaskByIdAndRepositoryUrlAsync(taskId, payload.Repository?.HtmlUrl);
                if (task != null)
                    return (task, null);
            }

            return (null, null);
        }

        private WebhookEventType MapEventType(string eventTypeHeader, string action, PullRequest pullRequest = null)
        {
            return eventTypeHeader switch
            {
                "push" => WebhookEventType.Push,
                "pull_request" when action == "opened" => WebhookEventType.MergeRequestOpen,
                "pull_request" when action == "closed" && pullRequest?.Merged == true => WebhookEventType.MergeRequestMerged,
                "pull_request" when action == "closed" && pullRequest?.Merged == false => WebhookEventType.MergeRequestRejected,
                "pull_request" when action == "reopened" => WebhookEventType.MergeRequestReopen,
                "create" => WebhookEventType.Unknown,
                _ => WebhookEventType.Unknown
            };
        }

        private async Task SendNotificationToUsers(AppTask task, string message, string status, string reviewStatus)
        {
            if (task.AssignedMemberId != null)
            {
                var assignedMember = await _memberRepository.GetMemberByIdAsync(task.AssignedMemberId);
                if (assignedMember != null && !string.IsNullOrEmpty(assignedMember.Email))
                {
                    await _notificationService.AddNotificationAsync(assignedMember.MemberId, message);
                    await _hubContext.Clients.User(assignedMember.MemberId).SendAsync("ReceiveTaskReminder", message);
                    Console.WriteLine($"[TaskService] Sent task reminder to {assignedMember.MemberId}, TaskId: {task.TaskId}, Message: {message}");
                }
            }

            if (task.ReviewerId != null)
            {
                var reviewer = await _memberRepository.GetMemberByIdAsync(task.ReviewerId);
                if (reviewer != null && !string.IsNullOrEmpty(reviewer.Email))
                {
                    await _notificationService.AddNotificationAsync(reviewer.MemberId, message);
                    await _hubContext.Clients.User(reviewer.Email).SendAsync("ReceiveTaskReminder", message);
                    Console.WriteLine($"[TaskService] Sent task reminder to {reviewer.Email}, TaskId: {task.TaskId}, Message: {message}");
                }
            }
        }

        public async Task<ApiResponse<List<TaskHistory>>> GetTaskHistoryAsync(string taskId, string? subtaskId)
        {
            try
            {
                var history = await _taskRepository.GetTaskHistoryAsync(taskId, subtaskId);
                return ApiResponse<List<TaskHistory>>.Ok(history);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetTaskHistory Error: {ex.Message}");
                return ApiResponse<List<TaskHistory>>.Fail("Server error");
            }
        }

        private async Task UpdateTaskProgress(string taskId)
        {
            var task = await _taskRepository.GetTaskByIdAsync(taskId);
            var subtasks = await _taskRepository.GetSubtasksByTaskAsync(taskId);
            if (task != null)
            {
                if (!subtasks.Any() || !task.IsContainer)
                {
                    // Không thay đổi tiến độ hoặc trạng thái nếu không phải container hoặc không có subtask
                    task.Progress = task.Progress;
                    task.Status = task.Status;
                }
                else
                {
                    // Tính tiến độ trung bình của các subtask
                    double totalProgress = 0;
                    int totalWeight = subtasks.Count;
                    foreach (var subtask in subtasks)
                    {
                        totalProgress += subtask.Progress;
                    }
                    task.Progress = (int)(totalProgress / totalWeight);

                    // Xác định trạng thái task cha
                    bool allSubtasksDone = subtasks.All(s => s.Status == AppTaskStatus.Done && (!s.IsDocumentRequired || s.ReviewStatus == ReviewStatus.Approved));
                    bool taskDocApproved = !task.IsDocumentRequired || task.ReviewStatus == ReviewStatus.Approved;

                    task.Status = allSubtasksDone && taskDocApproved
                        ? AppTaskStatus.Done
                        : subtasks.Any(s => s.Status == AppTaskStatus.InProgress)
                        ? AppTaskStatus.InProgress
                        : AppTaskStatus.ToDo;
                }
                await _taskRepository.UpdateTaskAsync(task);
            }
        }

        private bool IsValidWebhook(WebhookPayload payload)
        {
            var secret = _configuration["Webhook:Secret"];
            return true;
        }

        public async Task<ApiResponse<bool>> UpdateTaskStatusAsync(string taskId, UpdateStatusRequest request, string userId)
        {
            try
            {
                var task = await _taskRepository.GetTaskByIdAsync(taskId);
                if (task == null)
                    return ApiResponse<bool>.Fail("Task not found");

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<bool>.Fail(ErrorMessage.Unauthorized);

                if (!await _groupRepository.IsMemberInGroupAsync(task.GroupId, member.MemberId))
                    return ApiResponse<bool>.Fail(ErrorMessage.Unauthorized);

                var isLeader = await _groupRepository.IsLeaderAsync(task.GroupId, member.MemberId);
                var isAssigned = task.AssignedMemberId == member.MemberId;
                var isReviewer = task.ReviewerId == member.MemberId;
                if (!isLeader && !isAssigned && !isReviewer)
                    return ApiResponse<bool>.Fail("Only leader, assigned member, or reviewer can update task status");

                if (!Enum.IsDefined(typeof(AppTaskStatus), request.Status))
                    return ApiResponse<bool>.Fail("Invalid status value");

                task.Status = request.Status;
                task.ReviewStatus = request.ReviewStatus;
                await _taskRepository.UpdateTaskAsync(task);

                await UpdateTaskProgress(taskId);

                string message = $"Task '{task.Title}' status updated to {request.Status}";
                if (!string.IsNullOrEmpty(task.AssignedMemberId))
                    await _hubContext.Clients.User((await _memberRepository.GetMemberByIdAsync(task.AssignedMemberId))?.Email).SendAsync("ReceiveTaskNotification", message, taskId, null, DateTime.Now);
                if (!string.IsNullOrEmpty(task.ReviewerId))
                    await _hubContext.Clients.User((await _memberRepository.GetMemberByIdAsync(task.ReviewerId))?.Email).SendAsync("ReceiveTaskNotification", message, taskId, null, DateTime.Now);

                return ApiResponse<bool>.Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UpdateTaskStatusAsync Error: {ex.Message}");
                return ApiResponse<bool>.Fail("Đã xảy ra lỗi trong quá trình cập nhật trạng thái task");
            }
        }

        public async Task<TaskAttachment?> GetTaskAttachmentsAsync(string taskId)
        {
            var attachments = await _taskRepository.GetTaskAttachmentsAsync(taskId);
            return attachments;
        }

        public async Task<TaskAttachment?> GetSubtaskAttachmentsAsync(string taskId, string subtaskId)
        {
            var attachments = await _taskRepository.GetSubtaskAttachmentsAsync(taskId, subtaskId);
            return attachments;
        }
    }
}