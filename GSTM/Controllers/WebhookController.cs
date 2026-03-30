using GSTM.IService;
using GSTM.Requests;
using Microsoft.AspNetCore.Mvc;

namespace GSTM.Controllers
{
    [Route("api/")]
    [ApiController]
    public class WebhookController : ControllerBase
    {
        private readonly ITaskService _taskService;

        public WebhookController(ITaskService taskService)
        {
            _taskService = taskService;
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
    }
}