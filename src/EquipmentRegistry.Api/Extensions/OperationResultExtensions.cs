using EquipmentRegistry.Common.Results;
using EquipmentRegistry.Common.Validation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EquipmentRegistry.Api.Extensions;

/// <summary>
/// Converts the result of a business operation to an HTTP response: the value on success,
/// otherwise ProblemDetails with the status code matching the error type.
/// </summary>
public static class OperationResultExtensions
{
    /// <summary>
    /// Converts the result to 200 OK with the value, or to an error response (400 / 404 / 409).
    /// </summary>
    /// <typeparam name="T">Type of the value.</typeparam>
    /// <param name="result">The result of the operation.</param>
    /// <param name="controller">The controller handling the request.</param>
    /// <returns>The HTTP response.</returns>
    public static IActionResult ToActionResult<T>(this OperationResult<T> result, ControllerBase controller)
    {
        if (!result.IsSuccess)
        {
            return ToErrorResult(result.Error, controller);
        }

        var ok = controller.Ok(result.Value);
        return ok;
    }

    /// <summary>
    /// Converts the result of a create operation to 201 Created with the value and a Location header
    /// pointing to the new record, or to an error response (400 / 404 / 409).
    /// </summary>
    /// <typeparam name="T">Type of the value.</typeparam>
    /// <param name="result">The result of the operation.</param>
    /// <param name="controller">The controller handling the request.</param>
    /// <param name="actionName">Name of the action returning the created record.</param>
    /// <param name="getRouteValues">Creates the route values of that action from the created value.</param>
    /// <returns>The HTTP response.</returns>
    public static IActionResult ToCreatedResult<T>(
        this OperationResult<T> result, ControllerBase controller, string actionName, Func<T, object> getRouteValues)
    {
        if (!result.IsSuccess)
        {
            return ToErrorResult(result.Error, controller);
        }

        var created = controller.CreatedAtAction(actionName, getRouteValues(result.Value), result.Value);
        return created;
    }

    private static IActionResult ToErrorResult(OperationError error, ControllerBase controller)
    {
        var response = error.Type switch
        {
            ErrorType.Validation => controller.ValidationProblem(
                title: error.Message, modelStateDictionary: ToModelState(error.FieldErrors)),
            ErrorType.NotFound => controller.Problem(title: error.Message, statusCode: StatusCodes.Status404NotFound),
            ErrorType.Conflict => controller.Problem(title: error.Message, statusCode: StatusCodes.Status409Conflict),
            _ => throw new InvalidOperationException($"Unexpected error type {error.Type}.")
        };
        return response;
    }

    // ValidationProblemDetails are built from the model state; the keys are the camelCase field names
    // from the Business layer, so the client can show each error at its field.
    private static ModelStateDictionary ToModelState(FieldErrors fieldErrors)
    {
        var modelState = new ModelStateDictionary();
        foreach (var (field, messages) in fieldErrors)
        {
            foreach (var message in messages)
            {
                modelState.AddModelError(field, message);
            }
        }

        return modelState;
    }
}
