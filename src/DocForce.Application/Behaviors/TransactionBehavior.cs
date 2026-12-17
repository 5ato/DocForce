using DocForce.Application.Common.Dispatcher.Interfaces;
using DocForce.Application.Interfaces;
using DocForce.Domain.Common;
using Microsoft.Extensions.Logging;
using System.Data;

namespace DocForce.Application.Behaviors;

public interface ITransaction
{
    virtual IsolationLevel IsolationLevel => IsolationLevel.ReadCommitted;
}

public class TransactionBehavior<TRequest, TResponse>(
    IUnitOfWork unitOfWork, 
    ILogger<TransactionBehavior<TRequest, TResponse>> logger) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async ValueTask<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken = default)
    {
        if (request is not ITransaction transation)
            return await next(cancellationToken);

        await _unitOfWork.BeginTransactionAsync(transation.IsolationLevel, cancellationToken);
        try
        {
            var response = await next(cancellationToken);
            if (response is Result { IsFailure: true })
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return response;
            }
            await _unitOfWork.CommitTransactionAsync(cancellationToken);
            return response;
        }
        catch
        {
            logger.LogWarning("Rolling back transaction for {Request}", typeof(TRequest).Name);
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }
}