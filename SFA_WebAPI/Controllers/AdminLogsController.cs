using Microsoft.AspNetCore.Mvc;
using SFA_WebAPI.Services;

namespace SFA_WebAPI.Controllers;

[ApiController]
[Route("api/admin/logs")]
public sealed class AdminLogsController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly UniqueVisitorLogService _visitorLog;

    public AdminLogsController(IConfiguration configuration, IWebHostEnvironment environment, UniqueVisitorLogService visitorLog)
    {
        _configuration = configuration;
        _environment = environment;
        _visitorLog = visitorLog;
    }

    [HttpGet("chatbot")]
    public async Task<IActionResult> GetChatbotLog(CancellationToken cancellationToken)
    {
        if (!IsAuthorized()) return Unauthorized();
        var configuredPath = _configuration["BotQuestionLogPath"];
        var path = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.Combine(_environment.ContentRootPath, "data", "bot-question-log.txt")
            : Path.IsPathRooted(configuredPath) ? configuredPath : Path.Combine(_environment.ContentRootPath, configuredPath);
        if (!System.IO.File.Exists(path)) return Ok(string.Empty);
        return Content(await System.IO.File.ReadAllTextAsync(path, cancellationToken), "text/plain; charset=utf-8");
    }

    [HttpGet("visitors")]
    public async Task<IActionResult> GetUniqueVisitors(CancellationToken cancellationToken)
    {
        if (!IsAuthorized()) return Unauthorized();
        return Ok(new { uniqueIpAddresses = await _visitorLog.GetCountAsync(cancellationToken) });
    }

    private bool IsAuthorized()
    {
        var key = _configuration["AdminApiKey"];
        return !string.IsNullOrWhiteSpace(key)
            && Request.Headers.TryGetValue("X-API-KEY", out var provided)
            && string.Equals(provided.ToString(), key, StringComparison.Ordinal);
    }
}
