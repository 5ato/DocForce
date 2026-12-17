namespace DocForce.API.Authorization;

public static class AuthorizationPolicies
{
    public const string CommunityMember = "CommunityMemberOnly";
    public const string DocumentMember = "DocumentMemberOnly";
    public const string ProposalMember = "ProposalMemberOnly";
    public const string CommunityOwner = "OwnerCommunityOnly";
    public const string ProposalOwner = "ProposalOwnerOnly";
    public const string ProposalAuthor = "ProposalAuthorOnly";
}
