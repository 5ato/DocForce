export type UserDTO = {
  id: string;
  username: string;
  createdAt: string;
};

export type CommunityDTO = {
  id: string;
  name: string;
  ownerId: string;
};

export type DocumentDTO = {
  id: string;
  ownerId: string;
  communityId: string;
  slug: string;
  currentVersionId: string | null;
  currentVersionNumber: number | string;
};

export type VoteTallyDTO = {
  approved: number | string;
  pending: number | string;
  rejected: number | string;
};

export type WaitingVoteListItem = {
  voteId: string;
  proposalId: string;
  title: string;
  description: string | null;
  author: UserDTO;
  document: DocumentDTO;
  community: CommunityDTO;
  createdAt: string;
  expiresAt: string;
  tally: VoteTallyDTO;
};

export type MyProposalListItem = {
  proposalId: string;
  title: string;
  description: string | null;
  status: number | string;
  document: DocumentDTO;
  community: CommunityDTO;
  createdAt: string;
  expiresAt: string;
  closedAt: string | null;
  tally: VoteTallyDTO;
};

export type PagedResult<T> = {
  items: T[];
  pageNumber?: number | string;
  pageSize?: number | string;
  totalCount?: number | string;
  totalPages?: number | string;
};

export type VersionDocumentDetailDTO = {
  id: string;
  version: number | string;
  title: string;
  content: string;
  createdAt: string;
  author: UserDTO;
};

export type DocumentDetailDTO = {
  id: string;
  slug: string;
  communityId: string;
  createdAt: string;
  owner: UserDTO;
  currentVersion: VersionDocumentDetailDTO;
  openProposalsCount?: number | string;
};

export type VersionListItemDTO = {
  id: string;
  version: number | string;
  title: string;
  createdAt: string;
  author: UserDTO;
  // Факт: { proposalId, description, closedAt } вместо контрактного { id, description }
  proposal: {
    id?: string;
    proposalId?: string;
    description: string | null;
    closedAt?: string | null;
  } | null;
  isCurrent: boolean;
};

export type VersionListResponseDTO = {
  currentVersionId: string;
  items: VersionListItemDTO[];
};

export type VersionDetailDTO = {
  id: string;
  version: number | string;
  title: string;
  content: string;
  createdAt: string;
  author: UserDTO;
  proposal: {
    id?: string;
    proposalId?: string;
    title?: string;
    description: string | null;
    closedAt?: string | null;
  } | null;
  isCurrent: boolean;
};

/**
 * Фактический ответ by-slug: обёртка с документом и разрешениями
 * текущего пользователя (в спецификации описан только DocumentDetailDTO).
 */
export type DocumentBySlugDTO = {
  document: DocumentDetailDTO;
  permissions: PermissionDTO[];
};

export type ProposalListItemDTO = {
  proposalId: string;
  title: string;
  description: string | null;
  closedAt: string | null;
  status: number | string;
  author: UserDTO;
  createdAt: string;
  expiresAt: string;
  baseVersionId: string;
  tally: VoteTallyDTO;
};

export type PermissionDTO = {
  id: string;
  name: string;
};

export type RoleDTO = {
  id: string;
  communityId: string;
  name: string;
  permissions?: PermissionDTO[];
};

export type MembershipDTO = {
  memberId: string;
  joinedAt: string;
  isOwner: boolean;
  role: RoleDTO;
  permissions: PermissionDTO[];
};

export type MyCommunityDetailDTO = {
  communityId: string;
  name: string;
  owner: UserDTO;
  createdAt: string;
  membersCount: number | string;
  myMembership: MembershipDTO;
};

export type DocumentListItemDTO = {
  id: string;
  ownerId: string;
  communityId: string;
  slug: string;
  title: string;
  version: number | string;
  createdAt: string;
  updatedAt: string;
  owner: UserDTO;
  updatedBy: UserDTO;
};

export type MemberWithRolesDTO = {
  id: string;
  userId: string;
  communityId: string;
  createdAt: string;
  role: RoleDTO;
};

export type InvitationDTO = {
  id: string;
  communityId: string;
  roleId: string;
  expiresAt: string | null;
  maxUses: number | string | null;
  usedCount: number | string;
  createdAt: string;
  createdBy: string;
  revokedAt?: string | null;
};

/**
 * Проверка разрешения по нормализованному имени: backend отдаёт
 * `document.create`, целевые названия — `DocumentCreate`.
 */
export function hasPermission(
  permissions: PermissionDTO[] | undefined,
  normalizedTarget: string,
): boolean {
  if (!permissions) return false;
  const normalize = (name: string) =>
    name.toLowerCase().replace(/[^a-z]/g, "");
  return permissions.some(
    (permission) => normalize(permission.name) === normalizedTarget,
  );
}

export function toCount(value: number | string | undefined): number {
  const parsed = typeof value === "string" ? Number(value) : value;
  return typeof parsed === "number" && Number.isFinite(parsed) ? parsed : 0;
}
