using System.Net.Sockets;
using API.Models;
using Domain.Constants;
using Domain.Exceptions;
using FluentValidation;

namespace API.Middleware
{
    /// <summary>
    /// Translates every unhandled exception into a clean, business-oriented Vietnamese error response.
    /// Known failure shapes (validation, blockchain/RPC, DB conflict, bad input) are mapped to specific
    /// status codes + user-friendly messages; the raw exception is logged server-side and NEVER returned
    /// to the client (no technical/stack detail leaks). In Development a short debug hint is attached.
    /// </summary>
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;
        private readonly IHostEnvironment _env;

        public ExceptionHandlingMiddleware(
            RequestDelegate next,
            ILogger<ExceptionHandlingMiddleware> logger,
            IHostEnvironment env)
        {
            _next = next;
            _logger = logger;
            _env = env;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            // Client aborted the request (navigated away / closed tab). Not an error — don't log noise,
            // don't try to write a body (the socket is gone).
            if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
            {
                _logger.LogDebug("Request {Method} {Path} was cancelled by the client.",
                    context.Request.Method, context.Request.Path);
                return;
            }

            var (statusCode, message, errorCode, details) = Classify(exception);

            // Expected, client-caused failures (4xx) are normal API operation — log at Warning without a
            // stack. Reserve Error (with the exception + stack) for unexpected 5xx faults so the error
            // log stays signal, not noise.
            if (statusCode < 500)
                _logger.LogWarning("{Method} {Path} -> {StatusCode} {ErrorCode}: {Message}",
                    context.Request.Method, context.Request.Path, statusCode, errorCode, exception.Message);
            else
                _logger.LogError(exception, "Unhandled exception on {Method} {Path}: {Message}",
                    context.Request.Method, context.Request.Path, exception.Message);

            if (context.Response.HasStarted)
            {
                _logger.LogWarning("Response already started; cannot write error body for {Path}.",
                    context.Request.Path);
                return;
            }

            // In Development, attach a short technical hint to aid debugging — never in Production.
            if (details is null && _env.IsDevelopment())
                details = new { debug = $"{exception.GetType().Name}: {exception.Message}" };

            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new ErrorResponse
            {
                StatusCode = statusCode,
                Message = message,
                ErrorCode = errorCode,
                Details = details,
                Timestamp = DateTime.UtcNow
            });
        }

        /// <summary>Map an exception to (status, user-facing Vietnamese message, error code, details).</summary>
        private static (int statusCode, string message, string errorCode, object? details) Classify(Exception ex)
        {
            switch (ex)
            {
                // Our own domain/application exceptions already carry a business Vietnamese message.
                case BaseException be:
                    return (be.StatusCode, be.Message, be.ErrorCode, be.Details);

                // FluentValidation failures from the validation pipeline — surface per-field messages
                // (already Vietnamese) + a specific summary instead of a generic 500.
                case ValidationException fv:
                {
                    var fields = fv.Errors
                        .GroupBy(e => e.PropertyName)
                        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
                    var summary = fields.Values.SelectMany(v => v).Distinct().ToArray();
                    var message = summary.Length > 0 ? string.Join(" ", summary) : ErrorMessages.Validation;
                    return (422, message, ErrorCodes.ValidationError, fields);
                }

                // Malformed request body / query.
                case BadHttpRequestException:
                case System.Text.Json.JsonException:
                    return (400, ErrorMessages.BadRequest, ErrorCodes.BadRequest, null);

                case UnauthorizedAccessException:
                    return (403, "Bạn không có quyền thực hiện thao tác này.", ErrorCodes.Forbidden, null);
            }

            // Blockchain / RPC faults (Nethereum). Detected by walking the exception chain so the API
            // layer needn't reference Nethereum directly.
            if (IsBlockchainRevert(ex))
                return (400, ErrorMessages.TransactionReverted, ErrorCodes.TransactionReverted, null);
            if (IsBlockchainUnavailable(ex))
                return (503, ErrorMessages.BlockchainUnavailable, ErrorCodes.BlockchainUnavailable, null);

            // Database write conflicts (unique-index / concurrency).
            if (IsDbConflict(ex))
                return (409, ErrorMessages.Conflict, ErrorCodes.Conflict, null);

            // Anything else: a genuine unexpected fault — generic business message, full detail logged.
            return (500, ErrorMessages.Internal, ErrorCodes.InternalError, null);
        }

        private static bool ChainAny(Exception ex, Func<Exception, bool> predicate)
        {
            for (var e = (Exception?)ex; e is not null; e = e.InnerException)
                if (predicate(e)) return true;
            return false;
        }

        private static bool IsBlockchainRevert(Exception ex) => ChainAny(ex, e =>
        {
            var name = e.GetType().FullName ?? "";
            return name.Contains("SmartContractRevert", StringComparison.Ordinal)
                || name.Contains("ContractExecution", StringComparison.Ordinal)
                || e.Message.Contains("execution reverted", StringComparison.OrdinalIgnoreCase)
                || e.Message.Contains("revert", StringComparison.OrdinalIgnoreCase);
        });

        private static bool IsBlockchainUnavailable(Exception ex) => ChainAny(ex, e =>
        {
            var name = e.GetType().FullName ?? "";
            return name.StartsWith("Nethereum", StringComparison.Ordinal)
                || e is HttpRequestException
                || e is SocketException
                || e is TimeoutException;
        });

        private static bool IsDbConflict(Exception ex) => ChainAny(ex, e =>
        {
            var name = e.GetType().FullName ?? "";
            return name.Contains("DbUpdateConcurrencyException", StringComparison.Ordinal)
                || name.Contains("DbUpdateException", StringComparison.Ordinal)
                || name.Contains("SqlException", StringComparison.Ordinal);
        });
    }
}
