using ERP.BuildingBlocks.Domain;
using FluentValidation;
using MediatR;

namespace ERP.BuildingBlocks.Behaviors;

// Runs every registered FluentValidation validator for a request before its
// handler executes. Registered once, globally, in Program.cs — MediatR's pipeline
// is shared across all modules regardless of which module's DependencyInjection
// called AddMediatR, so this covers every command/query in the app rather than
// needing to be wired per module.
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (_validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);
            var failures = (await Task.WhenAll(_validators.Select(v => v.ValidateAsync(context, cancellationToken))))
                .SelectMany(result => result.Errors)
                .Where(failure => failure is not null)
                .ToList();

            if (failures.Count > 0)
                throw new DomainException(string.Join(" ", failures.Select(f => f.ErrorMessage)));
        }

        return await next(cancellationToken);
    }
}
