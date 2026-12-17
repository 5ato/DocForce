"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import {
  CircleAlert,
  Crown,
  FileText,
  Link2,
  Plus,
  Settings,
} from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import type {
  CommunityDetailDTO,
  DocumentListItemDTO,
  InvitationListItemDTO,
  MemberListItemDTO,
  PagedResult,
  UserDTO,
} from "@/lib/api-types";
import { hasPermission, toCount } from "@/lib/api-types";
import { formatDate, isExpiringSoon } from "@/lib/format-date";

const PAGE_SIZE = 50;

async function fetchJson<T>(
  path: string,
): Promise<{ status: number; data: T | null }> {
  try {
    const response = await fetch(path);
    if (!response.ok) return { status: response.status, data: null };
    return { status: response.status, data: (await response.json()) as T };
  } catch {
    return { status: 0, data: null };
  }
}

type SectionState<T> = {
  items: T[];
  page: number;
  totalCount: number;
  totalPages: number;
  status: "loading" | "ready" | "error" | "forbidden";
  loadingMore: boolean;
  moreError: boolean;
};

function initialSection<T>(): SectionState<T> {
  return {
    items: [],
    page: 1,
    totalCount: 0,
    totalPages: 1,
    status: "loading",
    loadingMore: false,
    moreError: false,
  };
}

function SectionSkeleton() {
  return (
    <div aria-hidden className="space-y-3 py-4">
      <div className="skeleton w-2/3" />
      <div className="skeleton w-1/2" />
      <div className="skeleton w-3/5" />
    </div>
  );
}

function SectionError({ onRetry }: { onRetry: () => void }) {
  return (
    <div
      className="notice notice-error mt-4 flex flex-wrap items-center justify-between gap-2"
      role="alert"
    >
      <span className="flex items-start gap-2 text-[13px] leading-[18px]">
        <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
        Не удалось загрузить список. Попробуйте ещё раз.
      </span>
      <button type="button" className="btn btn-secondary" onClick={onRetry}>
        Повторить
      </button>
    </div>
  );
}

function roleBadgeClass(roleName: string): string {
  const normalized = roleName.toLowerCase();
  if (normalized.includes("maintainer")) return "role-maintainer";
  if (normalized.includes("contributor")) return "role-contributor";
  return "role-reader";
}

function LoadMoreButton({
  visible,
  loading,
  onClick,
}: {
  visible: boolean;
  loading: boolean;
  onClick: () => void;
}) {
  if (!visible) return null;
  return (
    <button
      type="button"
      className="btn btn-secondary mt-4"
      disabled={loading}
      aria-busy={loading}
      onClick={onClick}
    >
      {loading ? "Загружаем…" : "Показать ещё"}
    </button>
  );
}

function MoreError({ onRetry }: { onRetry: () => void }) {
  return (
    <p className="field-error mt-2" role="alert">
      Не удалось подгрузить ещё.{" "}
      <button
        type="button"
        className="btn btn-ghost"
        style={{ minHeight: "auto", padding: "0 4px" }}
        onClick={onRetry}
      >
        Повторить
      </button>
    </p>
  );
}

function isInvitationActive(invitation: InvitationListItemDTO): boolean {
  if (invitation.expiresAt && new Date(invitation.expiresAt).getTime() < Date.now()) {
    return false;
  }
  if (invitation.maxUses !== null && invitation.maxUses !== undefined) {
    if (toCount(invitation.usedCount) >= toCount(invitation.maxUses)) return false;
  }
  return true;
}

export function CommunityDashboard({ communityId }: { communityId: string }) {
  const [me, setMe] = useState<UserDTO | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);

  const [detailStatus, setDetailStatus] = useState<
    "loading" | "ready" | "notfound" | "error"
  >("loading");
  const [detail, setDetail] = useState<CommunityDetailDTO | null>(null);

  const [documents, setDocuments] =
    useState<SectionState<DocumentListItemDTO>>(initialSection);
  const [members, setMembers] =
    useState<SectionState<MemberListItemDTO>>(initialSection);
  const [invitations, setInvitations] =
    useState<SectionState<InvitationListItemDTO>>(initialSection);

  const fetchDetail = useCallback(() => {
    return fetchJson<CommunityDetailDTO>(
      `/api/communities/${encodeURIComponent(communityId)}`,
    );
  }, [communityId]);

  const fetchDocumentsPage = useCallback(
    (page: number) =>
      fetchJson<PagedResult<DocumentListItemDTO>>(
        `/api/communities/${encodeURIComponent(communityId)}/documents?page=${page}&pageSize=${PAGE_SIZE}`,
      ),
    [communityId],
  );

  const fetchMembersPage = useCallback(
    (page: number) =>
      fetchJson<PagedResult<MemberListItemDTO>>(
        `/api/communities/${encodeURIComponent(communityId)}/members?page=${page}&pageSize=${PAGE_SIZE}`,
      ),
    [communityId],
  );

  const fetchInvitationsPage = useCallback(
    (page: number) =>
      fetchJson<PagedResult<InvitationListItemDTO>>(
        `/api/communities/${encodeURIComponent(communityId)}/invitations?page=${page}&pageSize=${PAGE_SIZE}`,
      ),
    [communityId],
  );

  function applyDetail(result: {
    status: number;
    data: CommunityDetailDTO | null;
  }) {
    if (result.status === 401) {
      setSessionExpired(true);
      return;
    }
    if (result.status === 404) {
      setDetailStatus("notfound");
      return;
    }
    if (!result.data) {
      setDetailStatus("error");
      return;
    }
    setDetail(result.data);
    setDetailStatus("ready");
  }

  function applyDocuments(
    result: { status: number; data: PagedResult<DocumentListItemDTO> | null },
    page: number,
    append: boolean,
  ) {
    if (result.status === 401) setSessionExpired(true);
    else if (!result.data) {
      setDocuments((prev) =>
        append
          ? { ...prev, loadingMore: false, moreError: true }
          : { ...prev, status: "error", loadingMore: false },
      );
    } else {
      const data = result.data;
      setDocuments((prev) => ({
        items: append
          ? [
              ...prev.items,
              ...data.items.filter(
                (item) => !prev.items.some((old) => old.id === item.id),
              ),
            ]
          : data.items,
        page: toCount(data.pageNumber) || page,
        totalCount: toCount(data.totalCount),
        totalPages: toCount(data.totalPages) || 1,
        status: "ready",
        loadingMore: false,
        moreError: false,
      }));
    }
  }

  function applyMembers(
    result: { status: number; data: PagedResult<MemberListItemDTO> | null },
    page: number,
    append: boolean,
  ) {
    if (result.status === 401) setSessionExpired(true);
    else if (!result.data) {
      setMembers((prev) =>
        append
          ? { ...prev, loadingMore: false, moreError: true }
          : { ...prev, status: "error", loadingMore: false },
      );
    } else {
      const data = result.data;
      setMembers((prev) => ({
        items: append
          ? [
              ...prev.items,
              ...data.items.filter(
                (item) =>
                  !prev.items.some((old) => old.memberId === item.memberId),
              ),
            ]
          : data.items,
        page: toCount(data.pageNumber) || page,
        totalCount: toCount(data.totalCount),
        totalPages: toCount(data.totalPages) || 1,
        status: "ready",
        loadingMore: false,
        moreError: false,
      }));
    }
  }

  function applyInvitations(
    result: { status: number; data: PagedResult<InvitationListItemDTO> | null },
    page: number,
    append: boolean,
  ) {
    if (result.status === 401) setSessionExpired(true);
    else if (result.status === 403 && !append) {
      setInvitations((prev) => ({ ...prev, status: "forbidden" }));
    } else if (!result.data) {
      setInvitations((prev) =>
        append
          ? { ...prev, loadingMore: false, moreError: true }
          : { ...prev, status: "error", loadingMore: false },
      );
    } else {
      const data = result.data;
      setInvitations((prev) => ({
        items: append
          ? [
              ...prev.items,
              ...data.items.filter(
                (item) => !prev.items.some((old) => old.id === item.id),
              ),
            ]
          : data.items,
        page: toCount(data.pageNumber) || page,
        totalCount: toCount(data.totalCount),
        totalPages: toCount(data.totalPages) || 1,
        status: "ready",
        loadingMore: false,
        moreError: false,
      }));
    }
  }

  useEffect(() => {
    let cancelled = false;

    void fetchDetail().then((result) => {
      if (!cancelled) applyDetail(result);
    });
    void fetchDocumentsPage(1).then((result) => {
      if (!cancelled) applyDocuments(result, 1, false);
    });
    void fetchMembersPage(1).then((result) => {
      if (!cancelled) applyMembers(result, 1, false);
    });
    void fetchInvitationsPage(1).then((result) => {
      if (!cancelled) applyInvitations(result, 1, false);
    });
    void fetchJson<UserDTO>("/api/users/me").then(({ status, data }) => {
      if (cancelled) return;
      if (status === 401) setSessionExpired(true);
      else if (data) setMe(data);
    });

    return () => {
      cancelled = true;
    };
    // apply* пересоздаются на рендере, эффект — один раз на маунте.
  }, [
    fetchDetail,
    fetchDocumentsPage,
    fetchMembersPage,
    fetchInvitationsPage,
    communityId,
  ]);

  function retryDetail() {
    setDetailStatus("loading");
    void fetchDetail().then(applyDetail);
  }

  function retryDocuments() {
    setDocuments({ ...initialSection<DocumentListItemDTO>(), status: "loading" });
    void fetchDocumentsPage(1).then((r) => applyDocuments(r, 1, false));
  }

  function loadMoreDocuments() {
    setDocuments((prev) => ({ ...prev, loadingMore: true, moreError: false }));
    const nextPage = documents.page + 1;
    void fetchDocumentsPage(nextPage).then((r) =>
      applyDocuments(r, nextPage, true),
    );
  }

  function retryMembers() {
    setMembers({ ...initialSection<MemberListItemDTO>(), status: "loading" });
    void fetchMembersPage(1).then((r) => applyMembers(r, 1, false));
  }

  function loadMoreMembers() {
    setMembers((prev) => ({ ...prev, loadingMore: true, moreError: false }));
    const nextPage = members.page + 1;
    void fetchMembersPage(nextPage).then((r) => applyMembers(r, nextPage, true));
  }

  function retryInvitations() {
    setInvitations({ ...initialSection<InvitationListItemDTO>(), status: "loading" });
    void fetchInvitationsPage(1).then((r) => applyInvitations(r, 1, false));
  }

  function loadMoreInvitations() {
    setInvitations((prev) => ({ ...prev, loadingMore: true, moreError: false }));
    const nextPage = invitations.page + 1;
    void fetchInvitationsPage(nextPage).then((r) =>
      applyInvitations(r, nextPage, true),
    );
  }

  const canCreateDocument = hasPermission(
    detail?.myMembership.permissions,
    "documentcreate",
  );
  const canManageMembers = hasPermission(
    detail?.myMembership.permissions,
    "membermanage",
  );
  const activeInvitations = invitations.items.filter(isInvitationActive);
  const newDocumentHref = `/c/${communityId}/new`;

  return (
    <div
      className="min-h-screen"
      style={{ background: "var(--bg)", color: "var(--text)" }}
    >
      <AppHeader username={me?.username ?? null} />

      <main className="mx-auto max-w-[1120px] px-4 pb-16 pt-12 md:px-8">
        {sessionExpired ? (
          <div className="mx-auto max-w-[480px] py-16 text-center">
            <h1 className="text-[24px] font-semibold leading-[30px]">
              Сессия истекла
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Войдите снова, чтобы открыть сообщество.
            </p>
            <Link href="/login" className="btn btn-primary mt-6">
              Войти
            </Link>
          </div>
        ) : detailStatus === "notfound" ? (
          <div className="mx-auto max-w-[480px] py-16 text-center">
            <h1 className="text-[24px] font-semibold leading-[30px]">
              Сообщество не найдено
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Страница не найдена или у вас нет к ней доступа.
            </p>
            <Link href="/home" className="btn btn-secondary mt-6">
              На главную
            </Link>
          </div>
        ) : (
          <>
            {detailStatus === "loading" && (
              <div aria-hidden className="space-y-3">
                <div className="skeleton w-64" style={{ height: "30px" }} />
                <div className="skeleton w-1/2" />
              </div>
            )}

            {detailStatus === "error" && (
              <SectionError onRetry={retryDetail} />
            )}

            {detail && (
              <div>
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <p className="muted">
                    <Link href="/home" style={{ color: "var(--muted)" }}>
                      Главная
                    </Link>
                    {" / "}
                    <span className="mono">{detail.id.slice(0, 8)}…</span>
                  </p>
                  <Link
                    href={`/c/${communityId}/settings`}
                    className="btn btn-secondary"
                  >
                    <Settings size={16} aria-hidden />
                    Настройки
                  </Link>
                </div>
                <h1 className="mt-2 break-words text-[24px] font-semibold leading-[30px]">
                  {detail.name}
                </h1>
                <p className="mt-2 flex flex-wrap items-center gap-x-2 gap-y-1 leading-[20px]" style={{ color: "var(--muted)" }}>
                  <span>
                    владелец — {detail.owner.username},{" "}
                    <time dateTime={detail.createdAt}>
                      {formatDate(detail.createdAt)}
                    </time>
                    {" · "}участников: {toCount(detail.membersCount)}
                  </span>
                  <span className={`badge ${roleBadgeClass(detail.myMembership.role.name)}`}>
                    {detail.myMembership.role.name}
                  </span>
                  {detail.myMembership.isOwner && (
                    <span className="badge role-maintainer">
                      <Crown size={14} aria-hidden />
                      Владелец
                    </span>
                  )}
                </p>
              </div>
            )}

            {/* Documents */}
            <section id="documents" className="mt-12 scroll-mt-16" aria-labelledby="documents-title">
              <div className="flex flex-wrap items-center justify-between gap-3">
                <div className="flex flex-wrap items-center gap-2">
                  <h2 id="documents-title" className="text-[18px] font-semibold leading-[24px]">
                    Документы
                  </h2>
                  {documents.status === "ready" && (
                    <span className="badge role-contributor">{documents.totalCount}</span>
                  )}
                </div>
                {canCreateDocument && (
                  <Link href={newDocumentHref} className="btn btn-primary">
                    <Plus size={16} aria-hidden />
                    Создать документ
                  </Link>
                )}
              </div>
              <p className="muted mt-1">
                Страницы сообщества. Ваши документы отмечены отдельно.
              </p>

              {documents.status === "loading" && <SectionSkeleton />}
              {documents.status === "error" && (
                <SectionError onRetry={retryDocuments} />
              )}

              {documents.status === "ready" && documents.items.length === 0 && (
                <div className="py-8 text-center">
                  <p style={{ color: "var(--muted)" }}>Здесь пока нет страниц.</p>
                  {canCreateDocument && (
                    <Link href={newDocumentHref} className="btn btn-secondary mt-4">
                      <Plus size={16} aria-hidden />
                      Создать документ
                    </Link>
                  )}
                </div>
              )}

              {documents.items.length > 0 && (
                <div className="mt-4" style={{ borderTop: "1px solid var(--border)" }}>
                  {documents.items.map((doc) => {
                    const isMine = !!me && doc.owner.id === me.id;
                    return (
                      <article
                        key={doc.id}
                        className="py-4"
                        style={{ borderBottom: "1px solid var(--border)" }}
                      >
                        <div className="flex flex-wrap items-start justify-between gap-3">
                          <div className="min-w-0 max-w-[68ch]">
                            <h3 className="flex flex-wrap items-center gap-2 text-[15px] font-semibold leading-[22px]">
                              <Link
                                href={`/c/${communityId}/d/${doc.slug}`}
                                className="break-words hover:underline"
                                style={{ color: "inherit" }}
                              >
                                {doc.title}
                              </Link>
                              {isMine && (
                                <span className="badge role-contributor">
                                  <FileText size={14} aria-hidden />
                                  Ваш документ
                                </span>
                              )}
                            </h3>
                            <p className="mono mt-1" style={{ color: "var(--muted)" }}>
                              /{doc.slug}
                            </p>
                            <p className="muted mt-1">
                              обновил {doc.updatedBy?.username ?? doc.owner.username},{" "}
                              <time dateTime={doc.updatedAt}>
                                {formatDate(doc.updatedAt)}
                              </time>
                            </p>
                          </div>
                          <span className="mono shrink-0" style={{ color: "var(--muted)" }}>
                            v{toCount(doc.version)}
                          </span>
                        </div>
                      </article>
                    );
                  })}
                </div>
              )}

              {documents.moreError && <MoreError onRetry={loadMoreDocuments} />}
              <LoadMoreButton
                visible={
                  documents.status === "ready" &&
                  documents.page < documents.totalPages &&
                  !documents.moreError
                }
                loading={documents.loadingMore}
                onClick={loadMoreDocuments}
              />
            </section>

            {/* Members */}
            <section id="members" className="mt-12 scroll-mt-16" aria-labelledby="members-title">
              <div className="flex flex-wrap items-center justify-between gap-3">
                <div className="flex flex-wrap items-center gap-2">
                  <h2 id="members-title" className="text-[18px] font-semibold leading-[24px]">
                    Участники
                  </h2>
                  {members.status === "ready" && (
                    <span className="badge role-contributor">{members.totalCount}</span>
                  )}
                </div>
                {canManageMembers && (
                  <Link href={`/c/${communityId}/members`} className="btn btn-secondary">
                    Управление участниками
                  </Link>
                )}
              </div>
              <p className="muted mt-1">Активные участники сообщества и их роли.</p>

              {members.status === "loading" && <SectionSkeleton />}
              {members.status === "error" && (
                <SectionError onRetry={retryMembers} />
              )}

              {members.status === "ready" && members.items.length === 0 && (
                <p className="py-8 text-center" style={{ color: "var(--muted)" }}>
                  В сообществе пока нет участников.
                </p>
              )}

              {members.items.length > 0 && (
                <div className="mt-4" style={{ borderTop: "1px solid var(--border)" }}>
                  {members.items.map((member) => {
                    const isSelf = !!me && member.user.id === me.id;
                    const isOwner =
                      member.isOwner ||
                      (detail?.owner.id
                        ? member.user.id === detail.owner.id
                        : false);
                    return (
                      <article
                        key={member.memberId}
                        className="flex flex-wrap items-center justify-between gap-3 py-3"
                        style={{ borderBottom: "1px solid var(--border)" }}
                      >
                        <div className="flex min-w-0 items-center gap-3">
                          <span
                            className="inline-flex h-8 w-8 shrink-0 items-center justify-center text-[13px] font-semibold uppercase"
                            style={{
                              borderRadius: "50%",
                              background: "var(--sunken)",
                              border: "1px solid var(--border)",
                              color: "var(--muted)",
                            }}
                            aria-hidden
                          >
                            {member.user.username.charAt(0)}
                          </span>
                          <div className="min-w-0">
                            <p className="flex flex-wrap items-center gap-2">
                              <span
                                className="truncate font-medium"
                                title={member.user.username}
                              >
                                {member.user.username}
                              </span>
                              {isSelf && (
                                <span className="badge role-contributor">Вы</span>
                              )}
                              {isOwner && (
                                <span className="badge role-maintainer">
                                  <Crown size={14} aria-hidden />
                                  Владелец
                                </span>
                              )}
                            </p>
                            <p className="muted mt-1">
                              в сообществе с{" "}
                              <time dateTime={member.joinedAt}>
                                {formatDate(member.joinedAt)}
                              </time>
                            </p>
                          </div>
                        </div>
                        <span className={`badge ${roleBadgeClass(member.role.name)}`}>
                          {member.role.name}
                        </span>
                      </article>
                    );
                  })}
                </div>
              )}

              {members.moreError && <MoreError onRetry={loadMoreMembers} />}
              <LoadMoreButton
                visible={
                  members.status === "ready" &&
                  members.page < members.totalPages &&
                  !members.moreError
                }
                loading={members.loadingMore}
                onClick={loadMoreMembers}
              />
            </section>

            {/* Invitations */}
            <section id="invitations" className="mt-12 scroll-mt-16" aria-labelledby="invitations-title">
              <div className="flex flex-wrap items-center justify-between gap-3">
                <div className="flex flex-wrap items-center gap-2">
                  <h2 id="invitations-title" className="text-[18px] font-semibold leading-[24px]">
                    Приглашения
                  </h2>
                  {invitations.status === "ready" && (
                    <span className="badge role-contributor">
                      {activeInvitations.length}
                    </span>
                  )}
                </div>
                {canManageMembers && (
                  <Link href={`/c/${communityId}/invitations`} className="btn btn-secondary">
                    Управление приглашениями
                  </Link>
                )}
              </div>
              <p className="muted mt-1">
                Действующие ссылки-приглашения: не истекшие и с доступными
                использованиями.
              </p>

              {invitations.status === "loading" && <SectionSkeleton />}
              {invitations.status === "error" && (
                <SectionError onRetry={retryInvitations} />
              )}

              {invitations.status === "forbidden" && (
                <p
                  className="notice mt-4 flex items-start gap-2 text-[13px] leading-[18px]"
                  style={{
                    background: "var(--neutral-soft)",
                    borderColor: "var(--neutral)",
                  }}
                >
                  <Link2 size={16} aria-hidden className="mt-[1px] shrink-0" />
                  Список приглашений доступен участникам с правом управления
                  сообществом.
                </p>
              )}

              {invitations.status === "ready" && activeInvitations.length === 0 && (
                <p className="py-8 text-center" style={{ color: "var(--muted)" }}>
                  Действующих приглашений нет.
                </p>
              )}

              {activeInvitations.length > 0 && (
                <div className="mt-4" style={{ borderTop: "1px solid var(--border)" }}>
                  {activeInvitations.map((invitation) => {
                    const roleName = invitation.role.name;
                    const soon =
                      invitation.expiresAt && isExpiringSoon(invitation.expiresAt);
                    return (
                      <article
                        key={invitation.id}
                        className="flex flex-wrap items-center justify-between gap-3 py-3"
                        style={{ borderBottom: "1px solid var(--border)" }}
                      >
                        <div className="min-w-0">
                          <p className="flex flex-wrap items-center gap-2">
                            {roleName ? (
                              <span className={`badge ${roleBadgeClass(roleName)}`}>
                                {roleName}
                              </span>
                            ) : (
                              <span className="mono" title={invitation.role.id}>
                                {invitation.role.id.slice(0, 13)}…
                              </span>
                            )}
                            <span className="text-[13px] leading-[18px]" style={{ color: "var(--muted)" }}>
                              {invitation.maxUses === null ||
                              invitation.maxUses === undefined
                                ? `использовано ${toCount(invitation.usedCount)}, без лимита`
                                : `использовано ${toCount(invitation.usedCount)} из ${toCount(invitation.maxUses)}`}
                            </span>
                          </p>
                          <p className="muted mt-1">
                            создал{" "}
                            <span title={invitation.createdBy.username}>
                              {invitation.createdBy.username}
                            </span>
                            {" · "}
                            <time dateTime={invitation.createdAt}>
                              {formatDate(invitation.createdAt)}
                            </time>
                          </p>
                        </div>
                        <p
                          className="text-[13px] leading-[18px]"
                          style={{
                            color: soon ? "var(--warning)" : "var(--muted)",
                            fontWeight: soon ? 600 : 400,
                          }}
                        >
                          {invitation.expiresAt ? (
                            <>
                              до{" "}
                              <time dateTime={invitation.expiresAt}>
                                {formatDate(invitation.expiresAt)}
                              </time>
                            </>
                          ) : (
                            "без срока"
                          )}
                        </p>
                      </article>
                    );
                  })}
                </div>
              )}

              {invitations.moreError && (
                <MoreError onRetry={loadMoreInvitations} />
              )}
              <LoadMoreButton
                visible={
                  invitations.status === "ready" &&
                  invitations.page < invitations.totalPages &&
                  !invitations.moreError
                }
                loading={invitations.loadingMore}
                onClick={loadMoreInvitations}
              />
            </section>
          </>
        )}
      </main>
    </div>
  );
}
