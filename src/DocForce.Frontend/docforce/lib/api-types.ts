export type UserRefDTO = {
  id: string;
  username: string;
};

export type UserDTO = {
  id: string;
  username: string;
  createdAt: string;
};

export type RoleRefDTO = {
  id: string;
  name: string;
};

export type CommunityRefDTO = {
  id: string;
  name: string;
};

export type DocumentRefDTO = {
  id: string;
  communityId: string;
  slug: string;
};

export type VersionRefDTO = {
  id: string;
  version: number | string;
};

export type ProposalRefDTO = {
  id: string;
  title: string;
  description: string | null;
};

export type CommunityListItemDTO = {
  id: string;
  name: string;
  owner: UserRefDTO;
  membersCount: number | string;
  myRole: RoleRefDTO;
  isOwner: boolean;
};

export type VoteTallyDTO = {
  approved: number | string;
  pending: number | string;
  rejected: number | string;
};

export type PendingVoteListItem = {
  proposalId: string;
  title: string;
  description: string | null;
  author: UserRefDTO;
  document: DocumentRefDTO;
  community: CommunityRefDTO;
  createdAt: string;
  expiresAt: string;
  isBaseOutdated: boolean;
  tally: VoteTallyDTO;
};

export type MyProposalListItem = {
  id: string;
  title: string;
  description: string | null;
  status: number | string;
  document: DocumentRefDTO;
  community: CommunityRefDTO;
  createdAt: string;
  expiresAt: string;
  closedAt: string | null;
  tally: VoteTallyDTO;
  resultingVersion: VersionRefDTO | null;
};

export type PagedResult<T> = {
  items: T[];
  pageNumber?: number | string;
  pageSize?: number | string;
  totalCount?: number | string;
  totalPages?: number | string;
};

export type DocumentCurrentVersionDTO = {
  id: string;
  version: number | string;
  title: string;
  content: string;
  createdAt: string;
  author: UserRefDTO;
};

export type DocumentPermissionsDTO = {
  canPropose: boolean;
  canDelete: boolean;
};

export type DocumentDetailDTO = {
  id: string;
  communityId: string;
  slug: string;
  createdAt: string;
  owner: UserRefDTO;
  currentVersion: DocumentCurrentVersionDTO;
  openProposalsCount: number | string;
  permissions: DocumentPermissionsDTO;
};

export type VersionListItemDTO = {
  id: string;
  version: number | string;
  title: string;
  createdAt: string;
  author: UserRefDTO;
  proposal: ProposalRefDTO | null;
  isCurrent: boolean;
};

export type VersionTimelineDTO = {
  currentVersionId: string;
  items: VersionListItemDTO[];
};

export type VersionDetailDTO = {
  id: string;
  version: number | string;
  title: string;
  content: string;
  createdAt: string;
  author: UserRefDTO;
  proposal: ProposalRefDTO | null;
  previousVersion: number | string | null;
  isCurrent: boolean;
};

export type ProposalListItemDTO = {
  id: string;
  title: string;
  description: string | null;
  status: number | string;
  author: UserRefDTO;
  createdAt: string;
  expiresAt: string;
  closedAt: string | null;
  baseVersion: number | string;
  isBaseOutdated: boolean;
  tally: VoteTallyDTO;
  myVote: number | string | null;
};

export type ProposalBaseVersionDTO = {
  id: string;
  version: number | string;
  title: string;
  content: string;
};

export type ProposalVoteDTO = {
  user: UserRefDTO;
  /** VoteDecision: 0 — Pending, 1 — Approve, 2 — Reject. */
  decision: number | string;
  comment: string | null;
  decidedAt: string | null;
};

export type ProposalPermissionsDTO = {
  canVote: boolean;
  canWithdraw: boolean;
  canRemoveVoters: boolean;
};

export type ProposalDetailDTO = {
  id: string;
  status: number | string;
  title: string;
  description: string | null;
  author: UserRefDTO;
  document: DocumentRefDTO;
  baseVersion: ProposalBaseVersionDTO;
  currentVersionNumber: number | string;
  isBaseOutdated: boolean;
  content: string;
  resultingVersion: VersionRefDTO | null;
  createdAt: string;
  expiresAt: string;
  closedAt: string | null;
  tally: VoteTallyDTO;
  votes: ProposalVoteDTO[];
  /** VoteDecision текущего пользователя; null — не голосующий. */
  myVote: number | string | null;
  permissions: ProposalPermissionsDTO;
};

/** VoteDecision из домена backend. */
export const VOTE_DECISION = {
  Pending: 0,
  Approve: 1,
  Reject: 2,
} as const;

export type MembershipDTO = {
  memberId: string;
  joinedAt: string;
  isOwner: boolean;
  role: RoleRefDTO;
  permissions: string[];
};

export type CommunityDetailDTO = {
  id: string;
  name: string;
  owner: UserRefDTO;
  createdAt: string;
  membersCount: number | string;
  myMembership: MembershipDTO;
};

export type DocumentListItemDTO = {
  id: string;
  slug: string;
  title: string;
  version: number | string;
  createdAt: string;
  updatedAt: string;
  owner: UserRefDTO;
  updatedBy: UserRefDTO;
  openProposalsCount: number | string;
};

export type MemberListItemDTO = {
  memberId: string;
  user: UserRefDTO;
  role: RoleRefDTO;
  isOwner: boolean;
  joinedAt: string;
};

export type PermissionListItemDTO = {
  id: string;
  name: string;
};

export type RoleListItemDTO = {
  id: string;
  name: string;
  isSystem: boolean;
  permissions: string[];
};

export type InvitationPreviewDTO = {
  communityId: string;
  communityName: string;
  roleName: string;
  expiresAt: string | null;
  alreadyMember: boolean;
};

export type InvitationListItemDTO = {
  id: string;
  role: RoleRefDTO;
  createdBy: UserRefDTO;
  createdAt: string;
  expiresAt: string | null;
  maxUses: number | string | null;
  usedCount: number | string;
};

/**
 * Проверка разрешения по нормализованному имени: backend отдаёт
 * `document.create`, целевые названия — `DocumentCreate`.
 */
export function hasPermission(
  permissions: readonly string[] | undefined,
  normalizedTarget: string,
): boolean {
  if (!permissions) return false;
  const normalize = (name: string) =>
    name.toLowerCase().replace(/[^a-z]/g, "");
  return permissions.some(
    (permission) => normalize(permission) === normalizedTarget,
  );
}

export function toCount(value: number | string | undefined | null): number {
  const parsed = typeof value === "string" ? Number(value) : value;
  return typeof parsed === "number" && Number.isFinite(parsed) ? parsed : 0;
}
