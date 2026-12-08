using DocForce.Domain.Common;
using DocForce.Domain.Documents;
using DocForce.Domain.Proposals;

namespace DocForce.Domain.DomainServices;

public interface IApplyVersionManager
{
    public Task<Result> ApplyVersion(Document document, Proposal proposal, CancellationToken cancellationToken = default);
}
