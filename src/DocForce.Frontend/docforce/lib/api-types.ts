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

export function toCount(value: number | string | undefined): number {
  const parsed = typeof value === "string" ? Number(value) : value;
  return typeof parsed === "number" && Number.isFinite(parsed) ? parsed : 0;
}
