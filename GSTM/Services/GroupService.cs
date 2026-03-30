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

namespace GSTM.Service
{
    public class GroupService : IGroupService
    {
        private readonly IGroupRepository _groupRepository;
        private readonly IMemberRepository _memberRepository;
        private readonly ITaskRepository _taskRepository;
        private readonly IHubContext<ChatHub> _hubContext;
        private readonly INotificationService _notificationService;
        private readonly IdGenerator _idGenerator;

        public GroupService(IGroupRepository groupRepository, IMemberRepository memberRepository, ITaskRepository taskRepository, IHubContext<ChatHub> hubContext, INotificationService notificationService, IdGenerator idGenerator)
        {
            _groupRepository = groupRepository;
            _memberRepository = memberRepository;
            _taskRepository = taskRepository;
            _hubContext = hubContext;
            _notificationService = notificationService;
            _idGenerator = idGenerator;
        }

        public async Task<ApiResponse<GroupDto>> CreateGroupAsync(GroupRequest request, string userId)
        {
            if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.LeaderId))
                return ApiResponse<GroupDto>.Fail(ErrorMessage.InvalidInput);

            var leader = await _memberRepository.GetMemberByIdAsync(request.LeaderId);
            if (leader == null)
                return ApiResponse<GroupDto>.Fail(ErrorMessage.InvalidLeader);

            var member = await _memberRepository.GetMemberByEmailAsync(userId);
            if (member == null)
                return ApiResponse<GroupDto>.Fail(ErrorMessage.Unauthorized);

            if (request.LeaderId != member.MemberId)
                return ApiResponse<GroupDto>.Fail(ErrorMessage.Unauthorized);

            var group = new Group
            {
                Name = request.Name,
                Description = request.Description,
                LeaderId = request.LeaderId,
                Link = Guid.NewGuid().ToString("N").Substring(0, 20)
            };

            await _groupRepository.AddGroupAsync(group);

            var groupMember = new GroupMember
            {
                GroupId = group.GroupId,
                MemberId = request.LeaderId,
                Role = RoleInGroup.Leader,
                JoinedAt = DateTime.Now
            };
            await _groupRepository.AddGroupMemberAsync(groupMember);

            return ApiResponse<GroupDto>.Ok(group.ToDto());
        }

        public async Task<ApiResponse<bool>> AddMemberToGroupAsync(string groupId, AddMemberToGroupRequest request, string userId)
        {
            try
            {
                var group = await _groupRepository.GetGroupByIdAsync(groupId);
                if (group == null)
                    return ApiResponse<bool>.Fail(ErrorMessage.GroupNotFound);

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<bool>.Fail(ErrorMessage.Unauthorized);

                if (group.LeaderId != member.MemberId)
                    return ApiResponse<bool>.Fail(ErrorMessage.Unauthorized);

                var memberAssigned = await _memberRepository.GetMemberByEmailAsync(request.Email);
                if (memberAssigned == null)
                    return ApiResponse<bool>.Fail(ErrorMessage.MemberNotFound);

                if (await _groupRepository.IsMemberInGroupAsync(groupId, memberAssigned.MemberId))
                    return ApiResponse<bool>.Fail(ErrorMessage.MemberAlreadyInGroup);

                var groupMember = new GroupMember
                {
                    GroupId = groupId,
                    MemberId = memberAssigned.MemberId,
                    Role = RoleInGroup.Member,
                    JoinedAt = DateTime.Now
                };
                await _groupRepository.AddGroupMemberAsync(groupMember);

                var groupMembers = await _groupRepository.GetGroupMembersAsync(groupId);
                var notificationMessage = $"{memberAssigned.Name} has been added to the group by {member.Name}.";
                foreach (var gm in groupMembers)
                {
                    if (gm.MemberId != memberAssigned.MemberId)
                    {
                        await _notificationService.AddNotificationAsync(gm.MemberId, notificationMessage);
                    }
                }

                await _hubContext.Clients.Group(groupId).SendAsync(
                    "ReceiveGroupNotification",
                    memberAssigned.MemberId,
                    notificationMessage,
                    DateTime.Now
                );

                return ApiResponse<bool>.Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return ApiResponse<bool>.Fail(ex.Message);
            }
        }

        public async Task<ApiResponse<bool>> DeleteGroupAsync(string groupId, string userId)
        {
            var group = await _groupRepository.GetGroupByIdAsync(groupId);
            if (group == null)
                return ApiResponse<bool>.Fail(ErrorMessage.GroupNotFound);

            if (group.LeaderId != userId)
                return ApiResponse<bool>.Fail(ErrorMessage.Unauthorized);

            var tasks = await _taskRepository.GetTasksByGroupAsync(groupId);
            foreach (var task in tasks)
            {
                await _taskRepository.DeleteTaskAsync(task.TaskId);
            }

            await _groupRepository.DeleteGroupAsync(groupId);
            return ApiResponse<bool>.Ok(true);
        }

        public async Task<ApiResponse<bool>> JoinByLinkAsync(string link, string userId)
        {
            var group = await _groupRepository.GetGroupByLinkAsync(link);
            if (group == null)
                return ApiResponse<bool>.Fail(ErrorMessage.InvalidInput);

            var member = await _memberRepository.GetMemberByIdAsync(userId);
            if (member == null)
                return ApiResponse<bool>.Fail(ErrorMessage.Unauthorized);

            if (await _groupRepository.IsMemberInGroupAsync(group.GroupId, member.MemberId))
                return ApiResponse<bool>.Fail(ErrorMessage.MemberAlreadyInGroup);

            var groupMember = new GroupMember
            {
                GroupId = group.GroupId,
                MemberId = member.MemberId,
                Role = RoleInGroup.Member,
                JoinedAt = DateTime.Now
            };
            await _groupRepository.AddGroupMemberAsync(groupMember);

            var groupMembers = await _groupRepository.GetGroupMembersAsync(group.GroupId);
            var notificationMessage = $"{member.Name} has joined the group.";
            foreach (var gm in groupMembers)
            {
                if (gm.MemberId != member.MemberId)
                {
                    await _notificationService.AddNotificationAsync(gm.MemberId, notificationMessage);
                }
            }

            // Send notification to Group that a new member joined
            await _hubContext.Clients.Group(group.GroupId).SendAsync(
                "ReceiveGroupNotification",
                member.Email,
                notificationMessage,
                DateTime.Now
            );

            return ApiResponse<bool>.Ok(true);
        }

        public async Task<ApiResponse<List<MemberDto>>> GetGroupMembersAsync(string groupId, string userId)
        {
            var group = await _groupRepository.GetGroupByIdAsync(groupId);
            if (group == null)
                return ApiResponse<List<MemberDto>>.Fail(ErrorMessage.GroupNotFound);

            var member = await _memberRepository.GetMemberByEmailAsync(userId);
            if (member == null)
                return ApiResponse<List<MemberDto>>.Fail(ErrorMessage.Unauthorized);

            if (!await _groupRepository.IsMemberInGroupAsync(groupId, member.MemberId))
                return ApiResponse<List<MemberDto>>.Fail(ErrorMessage.Unauthorized);

            var members = await _groupRepository.GetGroupMembersAsync(groupId);
            var memberDtos = members.ConvertAll(m => new MemberDto
            {
                MemberId = m.Member.MemberId,
                Name = m.Member.Name,
                Email = m.Member.Email,
                NotificationPreferences = m.Member.NotificationPreferences,
                JoinDate = m.JoinedAt,
                Role = m.Role.ToString(),
                IsActive = m.Member.IsActive
            });
            return ApiResponse<List<MemberDto>>.Ok(memberDtos);
        }

        public async Task<ApiResponse<PagedResult<MemberDto>>> GetGroupMembersAsync(string groupId, string userId, int pageNumber, int pageSize)
        {
            var group = await _groupRepository.GetGroupByIdAsync(groupId);
            if (group == null)
                return ApiResponse<PagedResult<MemberDto>>.Fail(ErrorMessage.GroupNotFound);

            var member = await _memberRepository.GetMemberByEmailAsync(userId);
            if (member == null)
                return ApiResponse<PagedResult<MemberDto>>.Fail(ErrorMessage.Unauthorized);

            if (!await _groupRepository.IsMemberInGroupAsync(groupId, member.MemberId))
                return ApiResponse<PagedResult<MemberDto>>.Fail(ErrorMessage.Unauthorized);

            var members = await _groupRepository.GetGroupMembersAsync(groupId);
            var totalRecords = members.Count;

            var pagedMembers = members
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var memberDtos = pagedMembers.ConvertAll(m => new MemberDto
            {
                MemberId = m.Member.MemberId,
                Name = m.Member.Name,
                Email = m.Member.Email,
                Description = m.Member.Description,
                Image = m.Member.Image,
                NotificationPreferences = m.Member.NotificationPreferences,
                JoinDate = m.JoinedAt,
                Role = m.Role.ToString(),
                IsActive = m.Member.IsActive
            });

            var pagedResult = new PagedResult<MemberDto>
            {
                Items = memberDtos,
                TotalRecords = totalRecords,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            return ApiResponse<PagedResult<MemberDto>>.Ok(pagedResult);
        }

        public async Task<ApiResponse<List<GroupDto>>> GetGroupsByMemberAsync(string memberId)
        {
            var member = await _memberRepository.GetMemberByIdAsync(memberId);
            if (member == null)
                return ApiResponse<List<GroupDto>>.Fail(ErrorMessage.MemberNotFound);

            var groups = await _groupRepository.GetGroupsByMemberAsync(memberId);
            var groupDtos = groups.Select(g => new GroupDto
            {
                GroupId = g.GroupId,
                Name = g.Name,
                Description = g.Description,
                LeaderName = g.Leader?.Name,
                MemberCount = g.GroupMembers.Count,
                Role = g.GroupMembers.FirstOrDefault(gm => gm.MemberId == memberId)?.Role.ToString(),
                GroupMemberId = g.GroupMembers.FirstOrDefault(gm => gm.MemberId == memberId)?.GroupMemberId,
                Link = g.Link,
                LeaderId = g.LeaderId
            }).ToList();

            return ApiResponse<List<GroupDto>>.Ok(groupDtos);
        }

        public async Task<ApiResponse<bool>> RemoveMemberFromGroupAsync(string groupId, string memberIdToRemove, string currentUserId)
        {
            var group = await _groupRepository.GetGroupByIdAsync(groupId);
            if (group == null)
                return ApiResponse<bool>.Fail(ErrorMessage.GroupNotFound);

            var currentUser = await _memberRepository.GetMemberByEmailAsync(currentUserId);
            if (currentUser == null)
                return ApiResponse<bool>.Fail(ErrorMessage.Unauthorized);

            var isMember = await _groupRepository.IsMemberInGroupAsync(groupId, memberIdToRemove);
            if (!isMember)
                return ApiResponse<bool>.Fail(ErrorMessage.MemberNotInGroup);

            if (group.LeaderId != currentUser.MemberId && currentUser.MemberId != memberIdToRemove)
                return ApiResponse<bool>.Fail(ErrorMessage.Unauthorized);

            if (group.LeaderId == memberIdToRemove)
                return ApiResponse<bool>.Fail("Leader cannot be removed from the group.");

            await _groupRepository.RemoveMemberFromGroupAsync(groupId, memberIdToRemove);

            var groupMembers = await _groupRepository.GetGroupMembersAsync(groupId);
            var removedMember = await _memberRepository.GetMemberByIdAsync(memberIdToRemove);
            var notificationMessage = $"{removedMember.Name} has left the group.";
            foreach (var gm in groupMembers)
            {
                if (gm.MemberId != memberIdToRemove)
                {
                    await _notificationService.AddNotificationAsync(gm.MemberId, notificationMessage);
                }
            }

            await _hubContext.Clients.Group(groupId).SendAsync(
                "ReceiveGroupNotification",
                removedMember.MemberId,
                notificationMessage,
                DateTime.Now
            );

            return ApiResponse<bool>.Ok(true);
        }

        public async Task<ApiResponse<GroupDto>> UpdateGroupAsync(string groupId, GroupRequest request, string userId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.LeaderId))
                    return ApiResponse<GroupDto>.Fail(ErrorMessage.InvalidInput);

                var group = await _groupRepository.GetGroupByIdAsync(groupId);
                if (group == null)
                    return ApiResponse<GroupDto>.Fail(ErrorMessage.GroupNotFound);

                var currentUser = await _memberRepository.GetMemberByEmailAsync(userId);
                if (currentUser == null)
                    return ApiResponse<GroupDto>.Fail(ErrorMessage.Unauthorized);

                if (group.LeaderId != currentUser.MemberId)
                    return ApiResponse<GroupDto>.Fail(ErrorMessage.Unauthorized);

                group.Name = request.Name;
                group.Description = request.Description;
                group.LeaderId = request.LeaderId;

                await _groupRepository.UpdateGroupAsync(group);

                return ApiResponse<GroupDto>.Ok(group.ToDto());
            }
            catch (Exception ex)
            {
                return ApiResponse<GroupDto>.Fail("An unexpected error occurred while updating the group.");
            }
        }

        public async Task<ApiResponse<PagedResult<GroupDto>>> GetGroupsByMemberAsync(string memberId, int pageNumber, int pageSize)
        {
            var member = await _memberRepository.GetMemberByIdAsync(memberId);
            if (member == null)
                return ApiResponse<PagedResult<GroupDto>>.Fail(ErrorMessage.MemberNotFound);

            var groups = await _groupRepository.GetGroupsByMemberAsync(memberId);
            var totalRecords = groups.Count;

            var pagedGroups = groups
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var groupDtos = pagedGroups.Select(g => new GroupDto
            {
                GroupId = g.GroupId,
                Name = g.Name,
                Description = g.Description,
                LeaderName = g.Leader?.Name,
                MemberCount = g.GroupMembers.Count,
                Role = g.GroupMembers.FirstOrDefault(gm => gm.MemberId == memberId)?.Role.ToString(),
                GroupMemberId = g.GroupMembers.FirstOrDefault(gm => gm.MemberId == memberId)?.GroupMemberId,
                LeaderId = g.LeaderId,
                Link = g.Link
            }).ToList();

            var pagedResult = new PagedResult<GroupDto>
            {
                Items = groupDtos,
                TotalRecords = totalRecords,
                PageNumber = pageNumber,
                PageSize = pageSize
            };

            return ApiResponse<PagedResult<GroupDto>>.Ok(pagedResult);
        }

        public async Task<ApiResponse<GroupDto>> GetGroupByIdAsync(string groupId, string userId)
        {
            try
            {
                var group = await _groupRepository.GetGroupByIdAsync(groupId);
                if (group == null)
                    return ApiResponse<GroupDto>.Fail(ErrorMessage.GroupNotFound);

                var member = await _memberRepository.GetMemberByEmailAsync(userId);
                if (member == null)
                    return ApiResponse<GroupDto>.Fail(ErrorMessage.Unauthorized);

                if (!await _groupRepository.IsMemberInGroupAsync(groupId, member.MemberId))
                    return ApiResponse<GroupDto>.Fail(ErrorMessage.Unauthorized);

                var groupDto = new GroupDto
                {
                    GroupId = group.GroupId,
                    Name = group.Name,
                    Description = group.Description,
                    LeaderName = group.Leader?.Name,
                    MemberCount = group.GroupMembers.Count,
                    Role = group.GroupMembers.FirstOrDefault(gm => gm.MemberId == member.MemberId)?.Role.ToString(),
                    GroupMemberId = group.GroupMembers.FirstOrDefault(gm => gm.MemberId == member.MemberId)?.GroupMemberId,
                    Link = group.Link,
                    LeaderId = group.LeaderId
                };

                return ApiResponse<GroupDto>.Ok(groupDto);
            }
            catch (Exception ex)
            {
                return ApiResponse<GroupDto>.Fail($"Lỗi khi lấy thông tin nhóm: {ex.Message}");
            }
        }
    }
}