using FluentValidation;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Behaviors
{
    public class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    {
        private readonly IEnumerable<IValidator<TRequest>> _validators;

        public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
            => _validators = validators;

        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken ct)
        {
            if (!_validators.Any()) return await next(ct);

            // Keep the structured failures so the global exception handler can surface per-field
            // messages (and a specific summary) instead of a generic 500. Throw FluentValidation's
            // ValidationException carrying the failure list (not a serialized string) so .Errors is
            // populated downstream.
            var failures = _validators
                .Select(v => v.Validate(new ValidationContext<TRequest>(request)))
                .SelectMany(r => r.Errors)
                .Where(e => e is not null)
                .ToList();

            if (failures.Count > 0)
                throw new ValidationException(failures);

            return await next(ct);
        }
    }
}
