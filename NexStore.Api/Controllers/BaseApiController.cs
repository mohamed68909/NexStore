using Microsoft.AspNetCore.Mvc;

namespace NexStore.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public abstract class BaseApiController : ControllerBase
    {
    }
}
