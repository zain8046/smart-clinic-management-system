using ClinicManagement.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagement.API.Controllers;

// Turns the service's answer (OpResult) into the right HTTP status code.
// Services decide WHAT happened; this one place decides which number goes with it.
public static class ControllerResultExtensions
{
    public static IActionResult ToAction<T>(this ControllerBase c, OpResult<T> r) => r.Outcome switch
    {
        Outcome.Ok => c.Ok(r.Response),
        Outcome.Created => c.StatusCode(StatusCodes.Status201Created, r.Response),
        Outcome.BadRequest => c.BadRequest(r.Response),
        Outcome.Forbidden => c.StatusCode(StatusCodes.Status403Forbidden, r.Response),
        Outcome.NotFound => c.NotFound(r.Response),
        Outcome.Conflict => c.Conflict(r.Response),
        _ => c.StatusCode(StatusCodes.Status500InternalServerError, r.Response)
    };

    // The signed-in user's id comes from the token ('sub'), never from anything the browser sends.
    public static string CurrentUserId(this ControllerBase c) =>
        c.User.FindFirst("sub")?.Value ?? throw new UnauthorizedAccessException("Missing user id.");
}
