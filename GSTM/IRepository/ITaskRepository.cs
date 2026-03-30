using GSTM.Models;
using GSTM.Requests;

namespace GSTM.IRepository
{
    public interface ITaskRepository
    {
        Task<AppTask> GetTaskByIdAsync(string taskId);
        Task<List<AppTask>>? GetTasksByGroupAsync(string groupId);
        Task<List<AppTask>> GetTasksByGroupAsync(string groupId, TaskFilterRequest filter);
        Task AddTaskAsync(AppTask task);
        Task UpdateTaskAsync(AppTask task);
        Task DeleteTaskAsync(string taskId);
        Task<int> CountTasksInGroupAsync(string groupId, string memberId);

        Task<AppTask> GetTaskByIdAndRepositoryUrlAsync(string taskId, string? repositoryUrl);
        Task<List<CommitDetail>> GetCommitsFromGitAsync(string repositoryUrl, string accessToken);
        Task<MergeRequestDetail> GetMergeRequestDetailAsync(string repositoryUrl, string mrId, string accessToken);

        // Manage SubTask
        Task<Subtask> GetSubtaskByIdAsync(string subtaskId);
        Task<List<Subtask>> GetSubtasksByTaskAsync(string taskId);
        Task AddSubtaskAsync(Subtask subtask);
        Task UpdateSubtaskAsync(Subtask subtask);
        Task DeleteSubtaskAsync(string subtaskId);

        Task<Subtask> GetSubtaskByRepositoryUrlAsync(string repositoryUrl);
        Task AddTaskAttachmentAsync(TaskAttachment attachment);
        Task AddTaskHistoryAsync(TaskHistory history);
        Task<List<TaskHistory>> GetTaskHistoryAsync(string taskId, string? subtaskId);

        Task<TaskAttachment?> GetTaskAttachmentsAsync(string taskId);
        Task<TaskAttachment?> GetSubtaskAttachmentsAsync(string taskId, string subtaskId);
    }
}