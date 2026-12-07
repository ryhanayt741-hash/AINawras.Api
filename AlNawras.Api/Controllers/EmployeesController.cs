using Identity.Application.Employees.DTOs;
using Identity.Application.Employees.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlNawras.Api.Controllers;

[ApiController]
[Route("api/employees")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeesController(IEmployeeService employeeService) => _employeeService = employeeService;

    private uint GetActorId() => uint.Parse(User.FindFirst("account_id")!.Value);

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await _employeeService.GetAllAsync(ct);
        return Ok(result.Value);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateEmployeeRequest request, CancellationToken ct)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _employeeService.CreateAsync(request, GetActorId(), ip, ct);
        if (!result.IsSuccess) return StatusCode(result.StatusCode, new { error = result.Error });
        return StatusCode(201, result.Value);
    }

    [HttpPut("{id:uint}")]
    public async Task<IActionResult> Update(uint id, [FromBody] UpdateEmployeeRequest request, CancellationToken ct)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _employeeService.UpdateAsync(id, request, GetActorId(), ip, ct);
        if (!result.IsSuccess) return StatusCode(result.StatusCode, new { error = result.Error });
        return Ok(result.Value);
    }

    [HttpPut("{id:uint}/permissions")]
    public async Task<IActionResult> UpdatePermissions(uint id, [FromBody] UpdateEmployeePermissionsRequest request, CancellationToken ct)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _employeeService.UpdatePermissionsAsync(id, request, GetActorId(), ip, ct);
        if (!result.IsSuccess) return StatusCode(result.StatusCode, new { error = result.Error });
        return Ok(result.Value);
    }

    [HttpPatch("{id:uint}/status")]
    public async Task<IActionResult> ChangeStatus(uint id, [FromBody] ChangeEmployeeStatusRequest request, CancellationToken ct)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _employeeService.ChangeStatusAsync(id, request, GetActorId(), ip, ct);
        if (!result.IsSuccess) return StatusCode(result.StatusCode, new { error = result.Error });
        return Ok(new { success = true });
    }
}