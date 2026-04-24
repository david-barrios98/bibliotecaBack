using Application.Common.Responses;
using Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace Api.Helpers
{
    public class BaseController : ControllerBase
    {
        protected IActionResult Success<T>(T data)
            => Ok(ApiResponse<T>.Ok(data));

        protected IActionResult Failure(List<string> errors)
            => BadRequest(ApiResponse<string>.Fail(errors));

        protected IActionResult FromResult(Result result)
        {
            if (result.Success)
                return Ok(ApiResponse<string>.Ok(string.Empty));

            return StatusCode(result.StatusCode, ApiResponse<string>.Fail(result.Errors));
        }

        protected IActionResult FromResult<T>(Result<T> result)
        {
            if (result.Success)
            {
                if (result.StatusCode == StatusCodes.Status201Created)
                    return StatusCode(StatusCodes.Status201Created, ApiResponse<T>.Ok(result.Data!));

                return Ok(ApiResponse<T>.Ok(result.Data!));
            }

            return StatusCode(result.StatusCode, ApiResponse<string>.Fail(result.Errors));
        }

        protected IActionResult SuccessOrNotFound<T>(T? data)
        {
            if (data == null) return CreateNotFound();

            if (data is System.Collections.IEnumerable enumerable)
            {
                var enumerator = enumerable.GetEnumerator();
                var hasItems = enumerator.MoveNext();

                if (!hasItems) return CreateNotFound();
            }

            return Success(data);
        }

        private IActionResult CreateNotFound()
            => NotFound(ApiResponse<string>.Fail(new List<string> { "El recurso solicitado no fue encontrado." }));
    }
}
