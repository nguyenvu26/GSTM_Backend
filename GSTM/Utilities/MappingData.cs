using GSTM.Dtos;
using GSTM.Enums;
using GSTM.Models;
using System.Threading.Tasks;

namespace GSTM.Utilities
{
    public static class MappingData
    {
        public static MemberDto ToDto(this Member member)
        {
            return new MemberDto
            {
                MemberId = member.MemberId,
                Name = member.Name,
                Email = member.Email,
                Description = member?.Description,
                Image = member?.Image,
                IsActive = member.IsActive
            };
        }

        public static GroupDto ToDto(this Group group)
        {
            return new GroupDto
            {
                GroupId = group.GroupId,
                Name = group.Name,
                Description = group.Description,
                LeaderName = group.Leader?.Name ?? "Chưa có trưởng nhóm",
                MemberCount = group.GroupMembers?.Count ?? 0,
                Role = group.GroupMembers?.FirstOrDefault()?.Role.ToString(),
                GroupMemberId = group.GroupMembers?.FirstOrDefault()?.GroupMemberId,
                LeaderId = group.LeaderId
            };
        }

        public static TaskDto ToDto(this AppTask task)
        {
            return new TaskDto
            {
                TaskId = task.TaskId,
                Title = task.Title,
                Description = task.Description,
                Attachments = task.Attachments,
                Deadline = task.Deadline,
                CreatedDate = task.CreatedDate,
                UpdatedDate = task.UpdatedDate,
                Status = task.Status,
                TaskType = task.TaskType,
                GroupId = task.GroupId,
                AssignedMemberId = task.AssignedMemberId,
                AssignedMemberName = task.AssignedMember?.Name,
                ReviewerId = task.ReviewerId,
                ReviewerName = task.Reviewer?.Name,
                Subtasks = task.Subtasks?.ConvertAll(st => st.ToDto()) ?? new List<SubtaskDto>(),
                ReviewStatus = task.ReviewStatus,
                RepositoryUrl = task.RepositoryUrl,
                IsDocumentRequired = task.IsDocumentRequired,
                IsContainer = task.IsContainer,
                Progress = task.Progress // task.Subtasks.Any() ? (int)Math.Round(task.Subtasks.Average(s => s.Progress)) : 0
            };
        }

        public static SubtaskDto ToDto(this Subtask subtask)
        {
            return new SubtaskDto
            {
                SubtaskId = subtask.SubtaskId,
                TaskId = subtask.TaskId,
                Title = subtask.Title,
                Description = subtask.Description,
                Attachments = subtask.Attachments,
                CreatedDate = subtask.CreatedDate,
                UpdatedDate = subtask.UpdatedDate,
                Status = subtask.Status,
                TaskType = subtask.TaskType,
                AssignedMemberId = subtask.AssignedMemberId,
                AssignedMemberName = subtask.AssignedMember?.Name,
                ReviewerId = subtask.ReviewerId,
                ReviewerName = subtask.Reviewer?.Name,
                IsDocumentRequired = subtask.IsDocumentRequired,
                Progress = subtask.Progress,
                ReviewStatus = subtask.ReviewStatus,
                RepositoryUrl = subtask.RepositoryUrl
            };
        }
    }
}