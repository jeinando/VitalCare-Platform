using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// Controllers that exist only to prove that ControllerRules accepts good ones and rejects bad ones.
namespace VitalCare.Modules.Sample.Infrastructure.Controllers
{
    internal sealed class ValidController : ControllerBase
    {
        [HttpGet]
        [AllowAnonymous]
        public ActionResult Public() => Ok();

        [HttpPost]
        [Authorize(Policy = "sample")]
        public ActionResult Protected() => Ok();
    }
}

namespace VitalCare.ArchitectureTests.Samples
{
    internal sealed class DatabaseController(DbContext database) : ControllerBase
    {
        [HttpGet]
        [AllowAnonymous]
        public ActionResult Read() => Ok(database.ContextId);
    }

    [AllowAnonymous]
    internal sealed class OpenController : ControllerBase
    {
        [HttpGet]
        [Authorize(Policy = "sample")]
        public ActionResult Read() => Ok();
    }

    internal sealed class UndeclaredController : ControllerBase
    {
        [HttpGet("nothing")]
        public ActionResult Nothing() => Ok();

        [HttpGet("no-policy")]
        [Authorize]
        public ActionResult NoPolicy() => Ok();

        [HttpGet("both")]
        [AllowAnonymous]
        [Authorize(Policy = "sample")]
        public ActionResult Both() => Ok();
    }
}
