namespace ClinicManagement.Application.Common;

// What happened, in terms the API can turn into an HTTP status code.
// ApiResponse<T> alone cannot say "this was a conflict" or "forbidden", so services and repositories
// return OpResult<T>: an Outcome plus the usual ApiResponse<T> body.
public enum Outcome
{
    Ok,          // 200
    Created,     // 201
    BadRequest,  // 400  invalid input or a rule was broken
    Forbidden,   // 403  signed in, but not allowed to touch this record
    NotFound,    // 404
    Conflict     // 409  the record is in the wrong state, or someone else changed it first
}

public class OpResult<T>
{
    public Outcome Outcome { get; private set; }
    public ApiResponse<T> Response { get; private set; } = null!;

    public bool IsSuccess => Outcome == Outcome.Ok || Outcome == Outcome.Created;
    public T? Data => Response.Data;

    public static OpResult<T> Ok(T data, string message = "Operation successful.") =>
        new() { Outcome = Outcome.Ok, Response = ApiResponse<T>.CreateSuccess(data, message) };

    public static OpResult<T> Created(T data, string message = "Created successfully.") =>
        new() { Outcome = Outcome.Created, Response = ApiResponse<T>.CreateSuccess(data, message) };

    public static OpResult<T> Fail(Outcome outcome, string message, params string[] errors) =>
        new() { Outcome = outcome, Response = ApiResponse<T>.CreateFailure(message, errors) };

    // Carry a failure over to a result of another type (used when a service passes a repository error on).
    public OpResult<TOther> AsFailure<TOther>() =>
        OpResult<TOther>.Fail(Outcome, Response.Message, Response.Errors);
}
