using DocForce.Application.Features.Documents.Commands;
using DocForce.Domain.Documents;
using DocForce.Share;
using DocForce.UnitTests.Application.Base;
using FluentAssertions;
using NSubstitute;

namespace DocForce.UnitTests.Application.Tests.Documents;

public class CreateDocumentCommandHandlerTests : DocumentHandlerTestBase
{
    private CreateDocumentCommandHandler CreateSut() => new(
        DocumentRepository, UnitOfWork, CommunityRepository, UserRepository);

    [Fact]
    public async Task Handle_ValidRequest_CreatesV1AndSaves_BR30()
    {
        Document? captured = null;
        DocumentRepository.AddAsync(Arg.Do<Document>(d => captured = d), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, ValidSlug, ValidTitle, ValidContent));

        result.IsSuccess.Should().BeTrue();
        captured.Should().NotBeNull();
        captured!.Slug.Should().Be(ValidSlug);
        captured.OwnerId.Should().Be(AuthorId);
        captured.CommunityId.Should().Be(CommunityId);
        captured.Versions.Should().HaveCount(1, "BR-30: v1 создаётся сразу");
        captured.Versions.Single().Version.Should().Be(1);
        captured.CurrentVersionId.Should().Be(captured.Versions.Single().Id);
        await UnitOfWork.Received(1).SaveEntitiesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_SlugExistsInCommunity_ReturnsSlugTaken_BR31()
    {
        DocumentRepository.SlugExistInCommunity(ValidSlug, CommunityId, Arg.Any<CancellationToken>())
            .Returns(true);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, ValidSlug, ValidTitle, ValidContent));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.Slug");
        await DocumentRepository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_NormalizesSlugBeforeUniquenessCheck_BR31()
    {
        DocumentRepository.SlugExistInCommunity(Arg.Any<string>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(false);
        var sut = CreateSut();

        await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, "  Deploy-Guide  ", ValidTitle, ValidContent));

        await DocumentRepository.Received(1).SlugExistInCommunity(
            "deploy-guide", CommunityId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnknownCommunity_ReturnsNotFound()
    {
        CommunityRepository.ExistById(CommunityId, Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, ValidSlug, ValidTitle, ValidContent));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Community.NotFound");
        await DocumentRepository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_UnknownAuthor_ReturnsNotFound()
    {
        UserRepository.UserExistById(AuthorId, Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, ValidSlug, ValidTitle, ValidContent));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("User.NotFound");
        await DocumentRepository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Theory]
    [InlineData("deploy_guide")]
    [InlineData("deploy guide")]
    [InlineData("-deploy")]
    [InlineData("deploy-")]
    [InlineData("deploy--guide")]
    [InlineData("deploy.guide")]
    [InlineData("deploy/guide")]
    [InlineData("привет")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_InvalidSlug_ReturnsSlugError_BR31(string slug)
    {
        var sut = CreateSut();

        var result = await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, slug, ValidTitle, ValidContent));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.Slug");
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_TooLongSlug_ReturnsSlugError_BR31()
    {
        var slug = new string('a', Constants.DocumentSlugMaxLength + 1);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, slug, ValidTitle, ValidContent));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Document.Slug");
    }

    [Fact]
    public async Task Handle_BoundarySlugLength_Succeeds_BR31()
    {
        var slug = new string('a', Constants.DocumentSlugMaxLength);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, slug, ValidTitle, ValidContent));

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_EmptyTitle_ReturnsTitleError_BR32(string? title)
    {
        var sut = CreateSut();

        var result = await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, ValidSlug, title!, ValidContent));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Title");
    }

    [Fact]
    public async Task Handle_TooShortTitle_ReturnsTitleError_BR32()
    {
        var title = new string('a', Constants.DocumentVersionTitleMinLength - 1);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, ValidSlug, title, ValidContent));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Title");
    }

    [Fact]
    public async Task Handle_TooLongTitle_ReturnsTitleError_BR32()
    {
        var title = new string('a', Constants.DocumentVersionTitleMaxLength + 1);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, ValidSlug, title, ValidContent));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Title");
    }

    [Fact]
    public async Task Handle_TooLongContent_ReturnsContentError_BR32()
    {
        var content = new string('a', Constants.DocumentVersionContentMaxLength + 1);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, ValidSlug, ValidTitle, content));

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("VersionDocument.Content");
    }

    [Fact]
    public async Task Handle_BoundaryTitleAndContentLengths_Succeeds_BR32()
    {
        var title = new string('a', Constants.DocumentVersionTitleMaxLength);
        var content = new string('a', Constants.DocumentVersionContentMaxLength);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, ValidSlug, title, content));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_ChecksSlugBeforeCommunityAndUser()
    {
        // Порядок в хендлере: slug → community → user → domain create
        DocumentRepository.SlugExistInCommunity(Arg.Any<string>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(true);
        var sut = CreateSut();

        await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, ValidSlug, ValidTitle, ValidContent));

        await CommunityRepository.DidNotReceiveWithAnyArgs().ExistById(default, default);
        await UserRepository.DidNotReceiveWithAnyArgs().UserExistById(default, default);
    }

    [Fact]
    public async Task Handle_DomainCreateFails_DoesNotAddOrSave()
    {
        var sut = CreateSut();

        await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, ValidSlug, "", ValidContent));

        await DocumentRepository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await UnitOfWork.DidNotReceiveWithAnyArgs().SaveEntitiesAsync(default);
    }

    [Fact]
    public async Task Handle_DoesNotCheckAuthorMembership()
    {
        // README 9.7: создание документа требует DocumentCreate (участник).
        // Хендлер не проверяет членство/права — авторизация в контроллере/pipeline.
        var sut = CreateSut();

        var result = await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, ValidSlug, ValidTitle, ValidContent));

        result.IsSuccess.Should().BeTrue("хендлер не знает про права (авторизация в контроллере)");
    }

    [Fact]
    public async Task Handle_PassesCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        var sut = CreateSut();

        await sut.Handle(new CreateDocumentCommand(
            CommunityId, AuthorId, ValidSlug, ValidTitle, ValidContent), cts.Token);

        await DocumentRepository.Received(1)
            .SlugExistInCommunity(ValidSlug, CommunityId, cts.Token);
        await CommunityRepository.Received(1).ExistById(CommunityId, cts.Token);
        await UserRepository.Received(1).UserExistById(AuthorId, cts.Token);
        await UnitOfWork.Received(1).SaveEntitiesAsync(cts.Token);
    }
}