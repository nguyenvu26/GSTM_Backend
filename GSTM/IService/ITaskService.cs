using GSTM.Dtos;
using GSTM.Models;
using GSTM.Requests;
using GSTM.Response;

namespace GSTM.IService
{
    public interface ITaskService
    {
        Task<ApiResponse<TaskDto>> CreateTaskAsync(TaskRequest request, string userId);
        Task<ApiResponse<TaskDto>> UpdateTaskAsync(string taskId, TaskRequest request, string userId);
        Task<ApiResponse<bool>> DeleteTaskAsync(string taskId, string userId);
        Task<ApiResponse<TaskDto>> GetTaskByIdAsync(string taskId, string userId);
        Task<ApiResponse<List<TaskDto>>> GetTasksByGroupAsync(string groupId, string userId);
        Task<ApiResponse<PagedResult<TaskDto>>> GetTasksByGroupAsync(string groupId, string userId, TaskFilterRequest filter);

        // Manage Subtask
        Task<ApiResponse<SubtaskDto>> CreateSubtaskAsync(string taskId, SubtaskRequest request, string userId);
        Task<ApiResponse<SubtaskDto>> GetSubtaskByIdAsync(string taskId, string subtaskId, string userId);
        Task<ApiResponse<SubtaskDto>> UpdateSubtaskAsync(string taskId, string subtaskId, SubtaskRequest request, string userId);
        Task<ApiResponse<bool>> DeleteSubtaskAsync(string taskId, string subtaskId, string userId);
        Task<ApiResponse<List<SubtaskDto>>> GetSubtasksByTaskAsync(string taskId, string userId);

        Task<ApiResponse<TaskAttachment>> UploadDocUrlAsync(string taskId, string subtaskId, DocUrlRequest request, string userId);
        Task<ApiResponse<TaskAttachment>> UploadDocUrlForTaskAsync(string taskId, DocUrlRequest request, string userId);
        Task<ApiResponse<bool>> ReviewDocAsync(string taskId, string subtaskId, ReviewRequest request, string userId);
        Task<ApiResponse<bool>> HandleWebhookAsync(WebhookPayload payload);
        Task<ApiResponse<List<TaskHistory>>> GetTaskHistoryAsync(string taskId, string? subtaskId);

        Task<ApiResponse<bool>> UpdateTaskStatusAsync(string taskId, UpdateStatusRequest request, string userId);

        Task<TaskAttachment?> GetTaskAttachmentsAsync(string taskId);
        Task<TaskAttachment?> GetSubtaskAttachmentsAsync(string taskId, string subtaskId);
        Task<ApiResponse<bool>> ReviewTaskDocumentAsync(string taskId, ReviewRequest request, string userId);
    }
}