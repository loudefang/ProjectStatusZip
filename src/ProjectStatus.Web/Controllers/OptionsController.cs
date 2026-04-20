using Microsoft.AspNetCore.Mvc;
using ProjectStatus.Business.Dtos;
using ProjectStatus.Business.Services;

namespace ProjectStatus.Web.Controllers;

[ApiController]
[Route("api/options")]
public class OptionsController : ControllerBase
{
    private readonly IOptionsService _svc;
    public OptionsController(IOptionsService svc) => _svc = svc;

    [HttpGet]
    public OptionsDto Get() => _svc.GetOptions();
}
