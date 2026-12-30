using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniLib.Application.Features.Configs;

namespace UniLib.WebAPI.Controllers;

/// <summary>Xem và cập nhật tham số nghiệp vụ trong bảng system_configs (chỉ Admin).</summary>
[Authorize(Policy = "Admin")]
public sealed class ConfigsController : ApiControllerBase
{
    /// <summary>GET /api/v1/configs</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SystemConfigDto>>> GetAll(CancellationToken ct) =>
        FromResult(await Sender.Send(new GetConfigsQuery(), ct));

    /// <summary>PUT /api/v1/configs</summary>
    [HttpPut]
    public async Task<ActionResult<IReadOnlyList<SystemConfigDto>>> Update(
        UpdateConfigsCommand command, CancellationToken ct) =>
        FromResult(await Sender.Send(command, ct));
}
