using DocForce.Application.Features.Documents.Commands;
using DocForce.Application.Interfaces;
using DocForce.Domain.Documents;
using DocForce.Domain.Proposals;
using DocForce.UnitTests.Application.Base;
using FluentAssertions;
using NSubstitute;

namespace DocForce.UnitTests.Application.Tests.Documents;

public class DeleteDocumentCommandHandlerTests : DocumentHandlerTestBase
{
    private DeleteDocumentCommandHandler CreateSut() => new(DocumentRepository, ProposalRepository, UnitOfWork);

    [Fact]
    public async Task Handle_ActiveDocument_SoftDeletesAndSaves_BR34()
    {
        var document = CreateValidDocument();
        var proposal = CreateValidProposal(document.Id);
        DocumentRepository.GetDocumentById(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(document);
        ProposalRepository.ListOpenByDocument(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([proposal]);
        var sut = CreateSut();

        var result = await sut.Handle(new DeleteDocumentCommand(document.Id));

        result.IsSuccess.Should().BeTrue();
        document.DeletedAt.Should().NotBeNull("BR-34: мягкое удаление");
        document.Versions.Should().HaveCount(1, "версии не удаляются");
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnknownDocument_ReturnsNotFound()
    {
        DocumentRepository.GetDocumentById(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((Document?)null);
        var sut = CreateSut();

        var result = await sut.Handle(new DeleteDocumentCommand(Guid.CreateVersion7()));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.NotFound");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_AlreadyDeleted_ReturnsAlreadyDeleted_BR34()
    {
        var document = CreateValidDocument();
        var proposal = CreateValidProposal(document.Id);
        ProposalRepository.ListOpenByDocument(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([proposal]);
        document.Delete();
        DocumentRepository.GetDocumentById(document.Id, Arg.Any<CancellationToken>()).Returns(document);
        var sut = CreateSut();

        var result = await sut.Handle(new DeleteDocumentCommand(document.Id));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.Delete");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_DoesNotQueryProposals_OutdatedHandling()
    {
        // BR-34: «открытые предложения закрываются как Outdated».
        // Хендлер этого НЕ делает — открытые предложения останутся Open (расхождение).
        var document = CreateValidDocument();
        var proposal = CreateValidProposal(document.Id);
        DocumentRepository.GetDocumentById(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(document);
        ProposalRepository.ListOpenByDocument(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([proposal]);
        var sut = CreateSut();

        await sut.Handle(new DeleteDocumentCommand(document.Id));

        document.DeletedAt.Should().NotBeNull();
        proposal.Status.Should().Be(ProposalStatus.Outdated);
    }

    [Fact]
    public async Task Handle_DoesNotCheckDocumentDeletePermission()
    {
        // README 9.8: удаление требует DocumentDelete. Авторизация — в контроллере/pipeline.
        var document = CreateValidDocument();
        var proposal = CreateValidProposal(document.Id);
        DocumentRepository.GetDocumentById(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(document);
        ProposalRepository.ListOpenByDocument(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([proposal]);
        var sut = CreateSut();

        var result = await sut.Handle(new DeleteDocumentCommand(document.Id));

        result.IsSuccess.Should().BeTrue("хендлер не знает про права");
    }

    [Fact]
    public async Task Handle_PassesCancellationToken()
    {
        var document = CreateValidDocument();
        var proposal = CreateValidProposal(document.Id);
        DocumentRepository.GetDocumentById(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(document);
        ProposalRepository.ListOpenByDocument(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns([proposal]);
        using var cts = new CancellationTokenSource();
        var sut = CreateSut();

        await sut.Handle(new DeleteDocumentCommand(document.Id), cts.Token);

        await DocumentRepository.Received(1).GetDocumentById(document.Id, cts.Token);
        await UnitOfWork.Received(1).SaveEntitiesAsync(cts.Token);
    }
}
