using DocForce.Domain.Common;
using DocForce.Domain.Common.Errors;
using DocForce.Domain.Documents;
using DocForce.Domain.DomainServices;
using DocForce.Domain.Proposals;

namespace DocForce.Infrastructure.DomainServices;

public class ApplyVersionManager(IDocumentRepository documentRepository, IProposalRepository proposalRepository) : IApplyVersionManager
{
    private readonly IDocumentRepository _documentRepository = documentRepository;
    private readonly IProposalRepository _proposalRepository = proposalRepository;

    public async Task<Result> ApplyVersion(Document document, Proposal proposal, CancellationToken cancellationToken = default)
    {
        if (document.CurrentVersionId != proposal.BaseVersionId)
        {
            proposal.MarkOutdated();
            return Result.Failure(new ConflictError("Document.BaseVersion", "BaseVersionId not equals CurrentVersionId"));
        }

        var applied = document.ApplyVersion(
            proposal.BaseVersionId, proposal.Title, proposal.Content, proposal.AuthorId, proposal.Id);
        if (applied.IsFailure)
            return applied;

        await _documentRepository.AddVersionAsync(applied.Value, cancellationToken);

        var allOpened = await _proposalRepository.ListOpenByDocument(document.Id, cancellationToken);
        foreach (var open in allOpened.Where(p => p.Id != proposal.Id))
            open.MarkOutdated();

        return Result.Success();
    }
}
