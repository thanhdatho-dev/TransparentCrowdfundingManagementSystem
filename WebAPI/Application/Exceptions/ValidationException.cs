using Domain.Exceptions;

namespace Application.Exceptions
{
    public class ValidationException(IDictionary<string, string[]> errors)
        : BaseException("Dữ liệu nhập vào không hợp lệ.", 422, "VALIDATION_ERROR", errors)
    {
        public IDictionary<string, string[]> Errors { get; } = errors;
    }
}
