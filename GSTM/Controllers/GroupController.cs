using GSTM.Hubs;
using GSTM.IService;
using GSTM.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace GSTM.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class GroupController : ControllerBase
    {
        private readonly IGroupService _groupService;

        public GroupController(IGroupService groupService)
        {
            _groupService = groupService;
        }

        [HttpPost]
        public async Task<IActionResult> CreateGroup([FromBody] GroupRequest request)
        {
            var response = await _groupService.CreateGroupAsync(request, User.Identity.Name);
            return response.Success ? Ok(response.Data) : BadRequest(response.ErrorMessage);
        }

        [HttpPost("{groupId}/members")]
        public async Task<IActionResult> AddMember(string groupId, [FromBody] AddMemberToGroupRequest request)
        {
            var response = await _groupService.AddMemberToGroupAsync(groupId, request, User.Identity.Name);
            return response.Success ? Ok(true) : BadRequest(response.ErrorMessage);
        }

        [HttpDelete("{groupId}")]
        public async Task<IActionResult> DeleteGroup([FromRoute]  string groupId)
        {
            var response = await _groupService.DeleteGroupAsync(groupId, User.Identity.Name);
            return response.Success ? NoContent() : BadRequest(response.ErrorMessage);
        }

        [HttpGet("{groupId}/members")]
        public async Task<IActionResult> GetGroupMembers([FromRoute] string groupId, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 6)
        {
            var response = await _groupService.GetGroupMembersAsync(groupId, User.Identity.Name, pageNumber, pageSize);
            return response.Success ? Ok(response.Data) : BadRequest(response.ErrorMessage);
        }

        [HttpGet("member/{memberId}")]
        public async Task<IActionResult> GetGroupsByMember([FromRoute] string memberId, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 8)
        {
            var response = await _groupService.GetGroupsByMemberAsync(memberId, pageNumber, pageSize);
            return response.Success ? Ok(response.Data) : BadRequest(response.ErrorMessage);
        }

        [HttpGet("member/{memberId}/detail")]
        public async Task<IActionResult> GetGroupDetailByMember([FromRoute] string memberId)
        {
            var response = await _groupService.GetGroupsByMemberAsync(memberId);
            return response.Success ? Ok(response.Data) : BadRequest(response.ErrorMessage);
        }

        [HttpDelete("{groupId}/members/{memberId}")]
        public async Task<IActionResult> RemoveMemberFromGroup([FromRoute] string groupId, [FromRoute] string memberId)
        {
            var response = await _groupService.RemoveMemberFromGroupAsync(groupId, memberId, User.Identity.Name);
            return response.Success ? Ok(true) : BadRequest(response.ErrorMessage);
        }

        [HttpPut("{groupId}")]
        public async Task<IActionResult> UpdateGroup([FromRoute] string groupId, [FromBody] GroupRequest request)
        {
            var response = await _groupService.UpdateGroupAsync(groupId, request, User.Identity.Name);
            return response.Success ? Ok(response.Data) : BadRequest(response.ErrorMessage);
        }

        [HttpGet("{groupId}/invite-link")]
        public async Task<IActionResult> GetInviteLink([FromRoute] string groupId)
        {
            var group = await _groupService.GetGroupByIdAsync(groupId, User.Identity.Name);
            if (!group.Success)
                return BadRequest(group.ErrorMessage);

            //if (group.Data.LeaderName != User.Identity.Name)
            //    return Unauthorized("Chỉ leader mới được lấy link mời.");

            return Ok(new { Link = group.Data.Link });
        }

        [HttpPost("join-by-link/{link}")]
        public async Task<IActionResult> JoinByLink([FromRoute] string link)
        {
            var response = await _groupService.JoinByLinkAsync(link, User.FindFirst("memberId")?.Value);
            return response.Success ? Ok(true) : BadRequest(response.ErrorMessage);
        }
    }
}