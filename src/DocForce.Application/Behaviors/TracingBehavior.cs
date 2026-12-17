using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Domain.Common;
using System.Diagnostics;

namespace DocForce.Application.Behaviors;

public class TracingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private static readonly ActivitySource Source = new("DocForce.Application", "1.0.0");
    public async ValueTask<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken = default)
    {
        using var activity = Source.StartActivity(typeof(TRequest).Name);

        try
        {
            var response = await next(cancellationToken);

            if (response is Result result)
            {
                activity?.SetTag("app.result", result.IsSuccess ? "succes" : "failure");
                if (result.IsFailure)
                    activity?.SetTag("app.error_code", result.Error!.Code);
            }
            return response;
        } 
        catch (Exception ex)
        {
            activity?.AddException(ex);
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            throw;
        }
    }
}
