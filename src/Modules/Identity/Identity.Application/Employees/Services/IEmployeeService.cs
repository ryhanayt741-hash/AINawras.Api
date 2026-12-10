using AlNawras.Shared.Common;
using Identity.Application.Employees.DTOs;

namespace Identity.Application.Employees.Services;

public interface IEmployeeService
{
    Task<Result<List<EmployeeDto>>> GetAllAsync(CancellationToken ct = default);
    Task<Result<EmployeeDto>> CreateAsync(CreateEmployeeRequest request, ulong actorUserId, CancellationToken ct = default);
    Task<Result<EmployeeDto>> UpdateAsync(ulong userId, UpdateEmployeeRequest request, ulong actorUserId, CancellationToken ct = default);
    Task<Result<EmployeeDto>> UpdatePermissionsAsync(ulong userId, UpdateEmployeePermissionsRequest request, ulong actorUserId, CancellationToken ct = default);
    Task<Result<bool>> ChangeStatusAsync(ulong userId, ChangeEmployeeStatusRequest request, ulong actorUserId, CancellationToken ct = default);
}