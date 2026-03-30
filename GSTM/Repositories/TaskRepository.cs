using GSTM.Constants;
using GSTM.Data;
using GSTM.Enums;
using GSTM.IRepository;
using GSTM.Models;
using GSTM.Requests;
using GSTM.Utilities;
using Microsoft.EntityFrameworkCore;
using System.Net.Http;
using System.Text.Json;

namespace GSTM.Repository
{
    public class TaskRepository : ITaskRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IdGenerator _idGenerator;
        private readonly HttpClient _httpClient;

        public TaskRepository(ApplicationDbContext context, IdGenerator idGenerator, HttpClient httpClient)
        {
            _context = context;
            _idGenerator = idGenerator;
            _httpClient = httpClient;
        }

        public async Task<AppTask> GetTaskByIdAsync(string taskId)
        {
            return await _context.Tasks
                .Include(t => t.AssignedMember)
                .Include(t => t.Reviewer)
                .Include(t => t.Group)
                .Include(t => t.Subtasks)
                .FirstOrDefaultAsync(t => t.TaskId == taskId);
        }

        public async Task<List<AppTask>>? GetTasksByGroupAsync(string groupId)
        {
            return await _context.Tasks
                .Where(t => t.GroupId == groupId)
                .Include(t => t.AssignedMember)
                .Include(t => t.Reviewer)
                .Include(t => t.Group)
                .Include(t => t.Subtasks)
                .ToListAsync();
        }

        public async Task<List<AppTask>> GetTasksByGroupAsync(string groupId, TaskFilterRequest filter)
        {
            var query = _context.Tasks
                .Where(t => t.GroupId == groupId)
                .Include(t => t.AssignedMember)
                .Include(t => t.Reviewer)
                .Include(t => t.Group)
                .Include(t => t.Subtasks)
                .AsQueryable();

            if (!string.IsNullOrEmpty(filter.TaskName))
            {
                query = query.Where(t => t.Title.Contains(filter.TaskName));
            }

            if (filter.Status.HasValue)
            {
                query = query.Where(t => t.Status == filter.Status.Value);
            }

            if (!string.IsNullOrEmpty(filter.MemberName))
            {
                query = query.Where(t => t.AssignedMember != null && t.AssignedMember.Name.Contains(filter.MemberName));
            }

            return await query.ToListAsync();
        }

        public async Task AddTaskAsync(AppTask task)
        {
            task.TaskId = await _idGenerator.GenerateIdAsync<AppTask>(AppConstant.TaskPrefix, "TaskId");
            task.CreatedDate = DateTime.UtcNow;
            task.Status = AppTaskStatus.ToDo; // NotStarted
            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateTaskAsync(AppTask task)
        {
            task.UpdatedDate = DateTime.UtcNow;
            _context.Tasks.Update(task);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteTaskAsync(string taskId)
        {
            var task = await GetTaskByIdAsync(taskId);
            if (task != null)
            {
                // Xóa TaskAttachments liên quan
                var taskAttachments = await _context.TaskAttachments
                    .Where(ta => ta.TaskId == taskId)
                    .ToListAsync();
                _context.TaskAttachments.RemoveRange(taskAttachments);

                // Xóa TaskHistory liên quan
                var taskHistory = await _context.TaskHistory
                    .Where(th => th.TaskId == taskId)
                    .ToListAsync();
                _context.TaskHistory.RemoveRange(taskHistory);

                _context.Tasks.Remove(task);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<int> CountTasksInGroupAsync(string groupId, string memberId)
        {
            return await _context.Tasks
                .Where(t => t.GroupId == groupId && t.AssignedMemberId == memberId && t.Status != AppTaskStatus.Done) // Completed
                .CountAsync();
        }

        public async Task<AppTask?> GetTaskByIdAndRepositoryUrlAsync(string taskId, string repositoryUrl)
        {
            return await _context.Tasks
                .Include(t => t.AssignedMember)
                .Include(t => t.Reviewer)
                .Include(t => t.Group)
                .Include(t => t.Subtasks)
                .FirstOrDefaultAsync(t => t.TaskId == taskId && t.RepositoryUrl == repositoryUrl);
        }

        public async Task<List<CommitDetail>> GetCommitsFromGitAsync(string repositoryUrl, string accessToken)
        {
            var uri = new Uri(repositoryUrl);
            var parts = uri.Segments;
            var owner = parts[1].TrimEnd('/');
            var repo = parts[2].TrimEnd('/');

            _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("token", accessToken);
            var response = await _httpClient.GetAsync($"https://api.github.com/repos/{owner}/{repo}/commits");
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<CommitDetail>>(content) ?? new List<CommitDetail>();
        }

        public async Task<MergeRequestDetail> GetMergeRequestDetailAsync(string repositoryUrl, string mrId, string accessToken)
        {
            var uri = new Uri(repositoryUrl);
            var parts = uri.Segments;
            var owner = parts[1].TrimEnd('/');
            var repo = parts[2].TrimEnd('/');

            _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("token", accessToken);
            var response = await _httpClient.GetAsync($"https://api.github.com/repos/{owner}/{repo}/pulls/{mrId}");
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<MergeRequestDetail>(content) ?? new MergeRequestDetail();
        }

        // Manage Subtask
        public async Task<Subtask> GetSubtaskByIdAsync(string subtaskId)
        {
            return await _context.Subtasks
                .Include(st => st.AssignedMember)
                .Include(st => st.Reviewer)
                .Include(st => st.Task)
                .FirstOrDefaultAsync(st => st.SubtaskId == subtaskId);
        }

        public async Task<List<Subtask>> GetSubtasksByTaskAsync(string taskId)
        {
            return await _context.Subtasks
                .Where(st => st.TaskId == taskId)
                .Include(st => st.AssignedMember)
                .Include(st => st.Reviewer)
                .ToListAsync();
        }

        public async Task AddSubtaskAsync(Subtask subtask)
        {
            subtask.SubtaskId = await _idGenerator.GenerateIdAsync<Subtask>(AppConstant.SubtaskPrefix, "SubtaskId");
            subtask.CreatedDate = DateTime.UtcNow;
            subtask.Status = AppTaskStatus.ToDo; // NotStarted
            _context.Subtasks.Add(subtask);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateSubtaskAsync(Subtask subtask)
        {
            subtask.UpdatedDate = DateTime.UtcNow;
            _context.Subtasks.Update(subtask);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteSubtaskAsync(string subtaskId)
        {
            var subtask = await GetSubtaskByIdAsync(subtaskId);
            if (subtask != null)
            {
                _context.Subtasks.Remove(subtask);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<Subtask> GetSubtaskByRepositoryUrlAsync(string repositoryUrl)
        {
            return await _context.Subtasks
                .Include(st => st.AssignedMember)
                .Include(st => st.Reviewer)
                .Include(st => st.Task)
                .FirstOrDefaultAsync(st => st.RepositoryUrl == repositoryUrl);
        }

        public async Task AddTaskAttachmentAsync(TaskAttachment attachment)
        {
            attachment.Id = await _idGenerator.GenerateIdAsync<TaskAttachment>(AppConstant.TaskAttachmentPrefix, "Id");
            _context.TaskAttachments.Add(attachment);
            await _context.SaveChangesAsync();
        }

        public async Task AddTaskHistoryAsync(TaskHistory history)
        {
            history.Id = await _idGenerator.GenerateIdAsync<TaskHistory>(AppConstant.TaskHistoryPrefix, "Id");
            _context.TaskHistory.Add(history);
            await _context.SaveChangesAsync();
        }

        public async Task<List<TaskHistory>> GetTaskHistoryAsync(string taskId, string? subtaskId)
        {
            var query = _context.TaskHistory
                .Where(th => th.TaskId == taskId);

            if (!string.IsNullOrEmpty(subtaskId))
                query = query.Where(th => th.SubtaskId == subtaskId);

            return await query.OrderByDescending(th => th.CreatedDate).ToListAsync();
        }

        public async Task<TaskAttachment?> GetTaskAttachmentsAsync(string taskId)
        {
            return await _context.TaskAttachments
                .Where(ta => ta.TaskId == taskId)
                .OrderByDescending(ta => ta.UploadedDate)
                .FirstOrDefaultAsync();
        }

        public async Task<TaskAttachment?> GetSubtaskAttachmentsAsync(string taskId, string subtaskId)
        {
            return await _context.TaskAttachments
                .Where(ta => ta.TaskId == taskId && ta.SubtaskId == subtaskId)
                .OrderByDescending(ta => ta.UploadedDate)
                .FirstOrDefaultAsync();
        }
    }
}