using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Api.Auth;
using TaskManagement.Api.Dtos;
using TaskManagement.Api.Services;

namespace TaskManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TasksController(ITaskService tasks) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<TaskSummaryDto>>> GetAll(
        [FromQuery] TaskQuery query, CancellationToken cancellationToken) =>
        Ok(await tasks.ListAsync(User.ToCaller(), query, cancellationToken));

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(CancellationToken cancellationToken) =>
        Ok(await tasks.SummaryAsync(User.ToCaller(), cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TaskDetailDto>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await tasks.GetAsync(User.ToCaller(), id, cancellationToken));

    [HttpPost]
    [ProducesResponseType<TaskDetailDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TaskDetailDto>> Create(TaskRequest request, CancellationToken cancellationToken)
    {
        var task = await tasks.CreateAsync(User.ToCaller(), request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TaskDetailDto>> Update(int id, TaskRequest request, CancellationToken cancellationToken) =>
        Ok(await tasks.UpdateAsync(User.ToCaller(), id, request, cancellationToken));

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<TaskDetailDto>> ChangeStatus(int id, TaskStatusRequest request, CancellationToken cancellationToken) =>
        // [Required] has already rejected a missing status.
        Ok(await tasks.ChangeStatusAsync(User.ToCaller(), id, request.Status!.Value, cancellationToken));

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await tasks.DeleteAsync(User.ToCaller(), id, cancellationToken);
        return NoContent();
    }
}
