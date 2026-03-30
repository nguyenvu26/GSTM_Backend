using GSTM.IService;
using GSTM.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GSTM.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class TaskController : ControllerBase
    {
        private readonly ITaskService _taskService;

        public TaskController(ITaskService taskService)
        {
            _taskService = taskService;
        }

        [HttpPost]
        public async Task<IActionResult> CreateTask([FromBody] TaskRequest request)
        {
            try
            {
                var userName = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userName))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.CreateTaskAsync(request, userName);
                return response.Success ? CreatedAtAction(nameof(GetTasksByGroup), new { groupId = request.GroupId }, response.Data) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"CreateTask Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpPut("{taskId}")]
        public async Task<IActionResult> UpdateTask(string taskId, [FromBody] TaskRequest request)
        {
            try
            {
                var userName = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userName))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.UpdateTaskAsync(taskId, request, userName);
                return response.Success ? Ok(response.Data) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UpdateTask Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpDelete("{taskId}")]
        public async Task<IActionResult> DeleteTask(string taskId)
        {
            try
            {
                var userName = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userName))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.DeleteTaskAsync(taskId, userName);
                return response.Success ? Ok(true) : BadRequest(false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"DeleteTask Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpGet("{taskId}")]
        public async Task<IActionResult> GetTaskById(string taskId)
        {
            try
            {
                var userName = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userName))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.GetTaskByIdAsync(taskId, userName);
                return response.Success ? Ok(response.Data) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetTaskById Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpGet("group/{groupId}")]
        public async Task<IActionResult> GetTasksByGroup(string groupId)
        {
            try
            {
                var userName = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                Console.WriteLine($"GetTasksByGroup: groupId={groupId}, userName={userName}");
                if (string.IsNullOrEmpty(userName))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.GetTasksByGroupAsync(groupId, userName);
                return response.Success ? Ok(response.Data) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetTasksByGroup Error: {ex.Message}, StackTrace: {ex.StackTrace}");
                return StatusCode(500, new { error = $"Server error: {ex.Message}" });
            }
        }

        [HttpPost("group/{groupId}/filter")]
        public async Task<IActionResult> GetTasksByGroup(string groupId, [FromBody] TaskFilterRequest filter)
        {
            try
            {
                var userName = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userName))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.GetTasksByGroupAsync(groupId, userName, filter);
                return response.Success ? Ok(response.Data) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetTasksByGroup Error: {ex.Message}, StackTrace: {ex.StackTrace}");
                return StatusCode(500, new { error = $"Server error: {ex.Message}" });
            }
        }

        // Manage Subtask
        [HttpPost("{taskId}/subtasks")]
        public async Task<IActionResult> CreateSubtask(string taskId, [FromBody] SubtaskRequest request)
        {
            try
            {
                var userName = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userName))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.CreateSubtaskAsync(taskId, request, userName);
                return response.Success ? CreatedAtAction(nameof(GetSubtasksByTask), new { taskId }, response.Data) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"CreateSubtask Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpGet("{taskId}/subtasks/{subtaskId}")]
        public async Task<IActionResult> GetSubtaskById(string taskId, string subtaskId)
        {
            try
            {
                var userName = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userName))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.GetSubtaskByIdAsync(taskId, subtaskId, userName);
                return response.Success ? Ok(response.Data) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetSubtaskById Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpPut("{taskId}/subtasks/{subtaskId}")]
        public async Task<IActionResult> UpdateSubtask(string taskId, string subtaskId, [FromBody] SubtaskRequest request)
        {
            try
            {
                var userName = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userName))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.UpdateSubtaskAsync(taskId, subtaskId, request, userName);
                return response.Success ? Ok(response.Data) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UpdateSubtask Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpDelete("{taskId}/subtasks/{subtaskId}")]
        public async Task<IActionResult> DeleteSubtask(string taskId, string subtaskId)
        {
            try
            {
                var userName = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userName))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.DeleteSubtaskAsync(taskId, subtaskId, userName);
                return response.Success ? Ok(true) : BadRequest(false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"DeleteSubtask Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpGet("{taskId}/subtasks")]
        public async Task<IActionResult> GetSubtasksByTask(string taskId)
        {
            try
            {
                var userName = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userName))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.GetSubtasksByTaskAsync(taskId, userName);
                return response.Success ? Ok(response.Data) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetSubtasksByTask Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        // Status

        [HttpPost("{taskId}/subtasks/{subtaskId}/attachments")]
        public async Task<IActionResult> UploadDocUrl(string taskId, string subtaskId, [FromBody] DocUrlRequest request)
        {
            try
            {
                var userId = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.UploadDocUrlAsync(taskId, subtaskId, request, userId);
                return response.Success ? Ok(response.Data) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UploadDocUrl Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpPost("{taskId}/attachments")]
        public async Task<IActionResult> UploadDocUrlForTask(string taskId, [FromBody] DocUrlRequest request)
        {
            try
            {
                var userId = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.UploadDocUrlForTaskAsync(taskId, request, userId);
                return response.Success ? Ok(response.Data) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UploadDocUrlForTask Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpPost("{taskId}/review")]
        public async Task<IActionResult> ReviewDocTask(string taskId, [FromBody] ReviewRequest request)
        {
            try
            {
                var userId = User.FindFirst("memberId")?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.ReviewTaskDocumentAsync(taskId, request, userId);
                return response.Success ? Ok(true) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ReviewDoc Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpPost("{taskId}/subtasks/{subtaskId}/review")]
        public async Task<IActionResult> ReviewDoc(string taskId, string subtaskId, [FromBody] ReviewRequest request)
        {
            try
            {
                var userId = User.FindFirst("memberId")?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.ReviewDocAsync(taskId, subtaskId, request, userId);
                return response.Success ? Ok(true) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ReviewDoc Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpPost("webhook")]
        public async Task<IActionResult> HandleWebhook([FromBody] WebhookPayload payload)
        {
            try
            {
                var response = await _taskService.HandleWebhookAsync(payload);
                return response.Success ? Ok(true) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Webhook Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpGet("{taskId}/history")]
        public async Task<IActionResult> GetTaskHistory(string taskId, [FromQuery] string? subtaskId)
        {
            try
            {
                var response = await _taskService.GetTaskHistoryAsync(taskId, subtaskId);
                return response.Success ? Ok(response.Data) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetTaskHistory Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpPut("{taskId}/status")]
        public async Task<IActionResult> UpdateTaskStatus(string taskId, [FromBody] UpdateStatusRequest request)
        {
            try
            {
                var userId = User.Identity?.Name ?? User.FindFirst("name")?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized(new { error = "User not authenticated" });

                var response = await _taskService.UpdateTaskStatusAsync(taskId, request, userId);
                return response.Success ? Ok(response.Data) : BadRequest(new { error = response.ErrorMessage });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"UpdateTaskStatus Error: {ex.Message}");
                return StatusCode(500, new { error = "Server error" });
            }
        }

        [HttpGet("{taskId}/attachment")]
        public async Task<IActionResult> GetTaskAttachments(string taskId)
        {
            try
            {
                var attachment = await _taskService.GetTaskAttachmentsAsync(taskId);
                return Ok(attachment);
            }
            catch (Exception ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpGet("{taskId}/subtasks/{subtaskId}/attachment")]
        public async Task<IActionResult> GetSubtaskAttachments(string taskId, string subtaskId)
        {
            try
            {
                var attachment = await _taskService.GetSubtaskAttachmentsAsync(taskId, subtaskId);
                return Ok(attachment);
            }
            catch (Exception ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }
    }
}