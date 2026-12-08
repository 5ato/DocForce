using DocForce.Application.Interfaces;
using DocForce.Application.Interfaces.Services;
using DocForce.Domain.Communities;
using DocForce.Domain.Documents;
using DocForce.Domain.DomainServices;
using DocForce.Domain.Invitations;
using DocForce.Domain.Permissions;
using DocForce.Domain.Proposals;
using DocForce.Domain.Users;
using DocForce.Infrastructure.Common;
using DocForce.Infrastructure.Common.Outbox;
using DocForce.Infrastructure.Context;
using DocForce.Infrastructure.DomainServices;
using DocForce.Infrastructure.Options;
using DocForce.Infrastructure.Repositories;
using DocForce.Infrastructure.Services;
using DocForce.Infrastructure.Workers;
using DocForce.Share;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DocForce.Infrastructure.Extensions;

public static class IServiceCollectionExtensions
{
    public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructureOptions(configuration);

        services.AddDbContext(configuration);
        services.AddRepository();
        services.AddServices();
    }

    internal static void AddInfrastructureOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOption>(configuration.GetSection(JwtOption.Section));
        services.Configure<InvitationOption>(configuration.GetSection(InvitationOption.Section));
    }

    internal static void AddDbContext(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(Constants.DocPostgresConnectionString);

        services.AddDbContext<ApplicationContext>(option =>
        {
            option.UseNpgsql(connectionString);
        });
    }

    internal static void AddRepository(this IServiceCollection services)
    {
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICommunityRepository, CommunityRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IInvitationRepository, InvitationRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IProposalRepository, ProposalRepository>();
    }

    internal static void AddServices(this IServiceCollection services)
    {
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IInvitationLinkService, InvitationLinkService>();

        services.AddScoped<IApplyVersionManager, ApplyVersionManager>();

        services.AddScoped<IReadCommunityService, EFReadCommunityService>();
        services.AddScoped<IReadUserService, EFReadUserService>();
        services.AddScoped<IReadPermissionService, EFReadPermissionService>();
        services.AddScoped<IReadInvitationService, EFReadInvitationService>();
        services.AddScoped<IReadDocumentService, EFReadDocumentService>();
        services.AddScoped<IReadProposalService, EFReadProposalService>();

        services.AddHostedService<RefreshTokenCleaner>();

        services.AddHostedService<PostgresOutboxDispatcher>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
    }
}
