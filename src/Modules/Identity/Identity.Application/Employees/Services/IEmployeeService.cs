using AlNawras.Shared.Common;
using Identity.Application.Employees.DTOs;

namespace Identity.Application.Employees.Services;

public interface IEmployeeService
{
    Task<Result<List<EmployeeDto>>> GetAllAsync(CancellationToken ct = default);
    Task<Result<EmployeeDto>> CreateAsync(CreateEmployeeRequest request, uint actorAccountId, string? ip, CancellationToken ct = default);
    Task<Result<EmployeeDto>> UpdateAsync(uint employeeId, UpdateEmployeeRequest request, uint actorAccountId, string? ip, CancellationToken ct = default);
    Task<Result<EmployeeDto>> UpdatePermissionsAsync(uint employeeId, UpdateEmployeePermissionsRequest request, uint actorAccountId, string? ip, CancellationToken ct = default);
    Task<Result<bool>> ChangeStatusAsync(uint employeeId, ChangeEmployeeStatusRequest request, uint actorAccountId, string? ip, CancellationToken ct = default);
}