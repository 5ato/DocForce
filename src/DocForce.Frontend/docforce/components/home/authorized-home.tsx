"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import {
  CircleAlert,
  CircleCheck,
  CircleDashed,
  CircleDot,
  CircleX,
  Crown,
  History,
  Plus,
  TimerOff,
  Undo2,
  type LucideIcon,
} from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import type {
  CommunityDTO,
  MyProposalListItem,
  PagedResult,
  UserDTO,
  VoteTallyDTO,
  WaitingVoteListItem,
} from "@/lib/api-types";
import { toCount } from "@/lib/api-types";
import { formatDate, isExpired, isExpiringSoon } from "@/lib/format-date";

const PAGE_SIZE = 50;

const PROPOSAL_STATUS: Record<
  number,
  { key: string; label: string; icon: LucideIcon }
> = {
  0: { key: "open", label: "Открыто", icon: CircleDot },
  1: { key: "approved", label: "Принято", icon: CircleCheck },
  2: { key: "rejected", label: "Отклонено", icon: CircleX },
  3: { key: "withdrawn", label: "Отозвано", icon: Undo2 },
  4: { key: "expired", label: "Истекло", icon: TimerOff },
  5: { key: "outdated", label: "Устарело", icon: History },
};

function StatusBadge({ status }: { status: number | string }) {
  const info = PROPOSAL_STATUS[toCount(status)];
  if (!info) {
    return <span className="badge status-withdrawn">Статус {String(status)}</span>;
  }
  const Icon = info.icon;
  return (
    <span className={`badge status-${info.key}`}>
      <Icon size={14} aria-hidden />
      {info.label}
    </span>
  );
}

function Tally({ tally }: { tally: VoteTallyDTO }) {
  const approved = toCount(tally.approved);
  const pending = toCount(tally.pending);
  const rejected = toCount(tally.rejected);
  const total = approved + pending + rejected;

  if (total === 0) {
    return <p className="muted">Голоса не зафиксированы</p>;
  }

  const segments: string[] = [
    ...Array.from({ length: approved }, () => "var(--success)"),
    ...Array.from({ length: rejected }, () => "var(--danger)"),
    ...Array.from({ length: pending }, () => "var(--border)"),
  ];

  return (
    <div>
      <p className="text-[13px] leading-[18px]" style={{ color: "var(--muted)" }}>
        Одобрили {approved} из {total}
        {rejected > 0 ? `, отклонили ${rejected}` : ""}
        {pending > 0 ? `, ожидают ${pending}` : ""}
      </p>
      <div className="mt-2 flex gap-[2px]" aria-hidden>
        {segments.map((color, index) => (
          <span key={index} className="h-1 flex-1" style={{ background: color }} />
        ))}
      </div>
    </div>
  );
}

async function fetchJson<T>(path: string): Promise<{ status: number; data: T | null }> {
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
  status: "loading" | "ready" | "error";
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
    <div className="notice notice-error mt-4 flex flex-wrap items-center justify-between gap-2" role="alert">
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

export function AuthorizedHome({ created }: { created: boolean }) {
  const [me, setMe] = useState<UserDTO | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);

  const [pending, setPending] = useState<SectionState<WaitingVoteListItem>>(
    initialSection,
  );
  const [mine, setMine] = useState<SectionState<MyProposalListItem>>(
    initialSection,
  );
  const [communities, setCommunities] = useState<SectionState<CommunityDTO>>(
    initialSection,
  );

  // Чистые fetch-функции без setState: состояние применяем в .then()
  // колбэках эффекта и обработчиков (правило set-state-in-effect).
  const fetchPendingPage = useCallback(
    (page: number) =>
      fetchJson<PagedResult<WaitingVoteListItem>>(
        `/api/users/me/pending-votes?page=${page}&pageSize=${PAGE_SIZE}`,
      ),
    [],
  );

  function applyPendingResult(
    result: { status: number; data: PagedResult<WaitingVoteListItem> | null },
    page: number,
    append: boolean,
  ) {
    const { status, data } = result;
    if (status === 401) {
      setSessionExpired(true);
      return;
    }
    if (!data) {
      setPending((prev) =>
        append
          ? { ...prev, loadingMore: false, moreError: true }
          : { ...prev, status: "error", loadingMore: false },
      );
      return;
    }
    setPending((prev) => ({
      items: append
        ? [
            ...prev.items,
            ...data.items.filter(
              (item) => !prev.items.some((old) => old.voteId === item.voteId),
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

  const fetchMinePage = useCallback(
    (page: number) =>
      fetchJson<PagedResult<MyProposalListItem>>(
        `/api/users/me/proposals?page=${page}&pageSize=${PAGE_SIZE}`,
      ),
    [],
  );

  function applyMineResult(
    result: { status: number; data: PagedResult<MyProposalListItem> | null },
    page: number,
    append: boolean,
  ) {
    const { status, data } = result;
    if (status === 401) {
      setSessionExpired(true);
      return;
    }
    if (!data) {
      setMine((prev) =>
        append
          ? { ...prev, loadingMore: false, moreError: true }
          : { ...prev, status: "error", loadingMore: false },
      );
      return;
    }
    setMine((prev) => ({
      items: append
        ? [
            ...prev.items,
            ...data.items.filter(
              (item) =>
                !prev.items.some((old) => old.proposalId === item.proposalId),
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

  const fetchCommunitiesPage = useCallback(
    (page: number) =>
      fetchJson<PagedResult<CommunityDTO>>(
        `/api/communities?page=${page}&pageSize=${PAGE_SIZE}`,
      ),
    [],
  );

  function applyCommunitiesResult(
    result: { status: number; data: PagedResult<CommunityDTO> | null },
    page: number,
    append: boolean,
  ) {
    const { status, data } = result;
    if (status === 401) {
      setSessionExpired(true);
      return;
    }
    if (!data) {
      setCommunities((prev) =>
        append
          ? { ...prev, loadingMore: false, moreError: true }
          : { ...prev, status: "error", loadingMore: false },
      );
      return;
    }
    setCommunities((prev) => ({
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

  useEffect(() => {
    let cancelled = false;

    void fetchPendingPage(1).then((result) => {
      if (!cancelled) applyPendingResult(result, 1, false);
    });
    void fetchMinePage(1).then((result) => {
      if (!cancelled) applyMineResult(result, 1, false);
    });
    void fetchCommunitiesPage(1).then((result) => {
      if (!cancelled) applyCommunitiesResult(result, 1, false);
    });
    void fetchJson<UserDTO>("/api/users/me").then(({ status, data }) => {
      if (cancelled) return;
      if (status === 401) setSessionExpired(true);
      else if (data) setMe(data);
    });

    return () => {
      cancelled = true;
    };
    // applyPendingResult / applyMineResult пересоздаются на рендере,
    // но намеренно не в зависимостях: эффект запускается один раз на маунте.
  }, [fetchPendingPage, fetchMinePage, fetchCommunitiesPage]);

  function retryPending() {
    setPending({ ...initialSection<WaitingVoteListItem>(), status: "loading" });
    void fetchPendingPage(1).then((result) =>
      applyPendingResult(result, 1, false),
    );
  }

  function retryMine() {
    setMine({ ...initialSection<MyProposalListItem>(), status: "loading" });
    void fetchMinePage(1).then((result) => applyMineResult(result, 1, false));
  }

  function loadMorePending() {
    setPending((prev) => ({ ...prev, loadingMore: true, moreError: false }));
    const nextPage = pending.page + 1;
    void fetchPendingPage(nextPage).then((result) =>
      applyPendingResult(result, nextPage, true),
    );
  }

  function loadMoreMine() {
    setMine((prev) => ({ ...prev, loadingMore: true, moreError: false }));
    const nextPage = mine.page + 1;
    void fetchMinePage(nextPage).then((result) =>
      applyMineResult(result, nextPage, true),
    );
  }

  function retryCommunities() {
    setCommunities({ ...initialSection<CommunityDTO>(), status: "loading" });
    void fetchCommunitiesPage(1).then((result) =>
      applyCommunitiesResult(result, 1, false),
    );
  }

  function loadMoreCommunities() {
    setCommunities((prev) => ({
      ...prev,
      loadingMore: true,
      moreError: false,
    }));
    const nextPage = communities.page + 1;
    void fetchCommunitiesPage(nextPage).then((result) =>
      applyCommunitiesResult(result, nextPage, true),
    );
  }

  return (
    <div
      className="min-h-screen"
      style={{ background: "var(--bg)", color: "var(--text)" }}
    >
      <AppHeader username={me?.username ?? null} showNav />

      <main className="mx-auto max-w-[1120px] px-4 pb-16 pt-12 md:px-8">
        {created && (
          <p
            className="notice mb-8 flex items-start gap-2 text-[13px] leading-[18px]"
            role="status"
            style={{ background: "var(--success-soft)", borderColor: "var(--success)" }}
          >
            <CircleCheck size={16} aria-hidden className="mt-[1px] shrink-0" />
            Сообщество создано. Теперь в нём можно создать первую страницу —
            она появится сразу в версии v1.
          </p>
        )}

        {sessionExpired ? (
          <div className="mx-auto max-w-[480px] py-16 text-center">
            <h1 className="text-[24px] font-semibold leading-[30px]">
              Сессия истекла
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Войдите снова, чтобы увидеть предложения и голоса.
            </p>
            <Link href="/login" className="btn btn-primary mt-6">
              Войти
            </Link>
          </div>
        ) : (
          <>
            <div className="flex flex-wrap items-start justify-between gap-4">
              <div className="max-w-[56ch]">
                <h1 className="text-[24px] font-semibold leading-[30px]">Главная</h1>
                <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
                  Предложения, по которым нужен ваш голос, и все ваши
                  предложения — от новых до закрытых.
                </p>
              </div>
              <Link href="/communities/new" className="btn btn-primary">
                <Plus size={16} aria-hidden />
                Создать сообщество
              </Link>
            </div>

            {/* My communities */}
            <section
              id="communities"
              className="mt-12 scroll-mt-16"
              aria-labelledby="communities-title"
            >
              <div className="flex flex-wrap items-center gap-2">
                <h2
                  id="communities-title"
                  className="text-[18px] font-semibold leading-[24px]"
                >
                  Мои сообщества
                </h2>
                {communities.status === "ready" && (
                  <span className="badge role-contributor">
                    {communities.totalCount}
                  </span>
                )}
              </div>
              <p className="muted mt-1">
                Сообщества, в которых вы состоите. У отмеченных вы владелец.
              </p>

              {communities.status === "loading" && (
                <>
                  <span className="sr-only" role="status">
                    Загружаем ваши сообщества
                  </span>
                  <div aria-hidden className="mt-4 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                    <div className="skeleton" style={{ height: "92px" }} />
                    <div className="skeleton" style={{ height: "92px" }} />
                    <div className="skeleton" style={{ height: "92px" }} />
                  </div>
                </>
              )}

              {communities.status === "error" && (
                <SectionError onRetry={retryCommunities} />
              )}

              {communities.status === "ready" &&
                communities.items.length === 0 && (
                  <div className="py-8 text-center">
                    <p style={{ color: "var(--muted)" }}>
                      У вас пока нет сообществ. Создайте первое — и пригласите
                      команду.
                    </p>
                    <Link href="/communities/new" className="btn btn-secondary mt-4">
                      <Plus size={16} aria-hidden />
                      Создать сообщество
                    </Link>
                  </div>
                )}

              {communities.items.length > 0 && (
                <div className="mt-4 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                  {communities.items.map((community) => {
                    const isOwner = !!me && community.ownerId === me.id;
                    return (
                      <Link
                        key={community.id}
                        href={`/c/${community.id}`}
                        className="card"
                        aria-label={`Сообщество ${community.name}`}
                      >
                        <h3 className="break-words text-[15px] font-semibold leading-[22px]">
                          {community.name}
                        </h3>
                        {isOwner ? (
                          <p
                            className="mt-2 flex items-center gap-2 text-[13px] leading-[18px]"
                            style={{ color: "var(--muted)" }}
                          >
                            <Crown
                              size={14}
                              aria-hidden
                              style={{ color: "var(--text)" }}
                            />
                            Вы владелец
                          </p>
                        ) : (
                          <p className="muted mt-2">Участник</p>
                        )}
                        <p
                          className="mono mt-2 truncate"
                          style={{ color: "var(--muted)" }}
                          title={community.id}
                        >
                          {community.id.slice(0, 8)}…
                        </p>
                      </Link>
                    );
                  })}
                </div>
              )}

              {communities.moreError && (
                <p className="field-error mt-2" role="alert">
                  Не удалось подгрузить ещё.{" "}
                  <button
                    type="button"
                    className="btn btn-ghost"
                    style={{ minHeight: "auto", padding: "0 4px" }}
                    onClick={loadMoreCommunities}
                  >
                    Повторить
                  </button>
                </p>
              )}

              {communities.status === "ready" &&
                communities.page < communities.totalPages &&
                !communities.moreError && (
                  <button
                    type="button"
                    className="btn btn-secondary mt-4"
                    disabled={communities.loadingMore}
                    aria-busy={communities.loadingMore}
                    onClick={loadMoreCommunities}
                  >
                    {communities.loadingMore ? "Загружаем…" : "Показать ещё"}
                  </button>
                )}
            </section>

            {/* Pending votes */}
            <section id="pending" className="mt-12 scroll-mt-16" aria-labelledby="pending-title">
              <div className="flex flex-wrap items-center gap-2">
                <h2 id="pending-title" className="text-[18px] font-semibold leading-[24px]">
                  Нужно ваше голосование
                </h2>
                {pending.status === "ready" && (
                  <span className="badge vote-pending">
                    <CircleDashed size={14} aria-hidden />
                    {pending.totalCount}
                  </span>
                )}
              </div>
              <p className="muted mt-1">
                Открытые предложения из снимка голосующих, где ваш голос ещё
                не отдан.
              </p>

              {pending.status === "loading" && (
                <>
                  <span className="sr-only" role="status">Загружаем предложения для голосования</span>
                  <SectionSkeleton />
                </>
              )}

              {pending.status === "error" && (
                <SectionError onRetry={retryPending} />
              )}

              {pending.status === "ready" && pending.items.length === 0 && (
                <p className="py-8 text-center leading-[20px]" style={{ color: "var(--muted)" }}>
                  Сейчас предложений, где нужен ваш голос, нет.
                </p>
              )}

              {pending.items.length > 0 && (
                <div className="mt-4" style={{ borderTop: "1px solid var(--border)" }}>
                  {pending.items.map((item) => {
                    const expired = isExpired(item.expiresAt);
                    const soon = !expired && isExpiringSoon(item.expiresAt);
                    return (
                      <article
                        key={item.voteId}
                        className="py-4"
                        style={{ borderBottom: "1px solid var(--border)" }}
                      >
                        <div className="flex flex-wrap items-start justify-between gap-3">
                          <div className="min-w-0 max-w-[68ch]">
                            <h3 className="text-[15px] font-semibold leading-[22px]">
                              {item.title}
                            </h3>
                            {item.description && (
                              <p className="mt-1 line-clamp-2 leading-[20px]" style={{ color: "var(--muted)" }}>
                                {item.description}
                              </p>
                            )}
                            <p className="muted mt-2">
                              <span className="mono">{item.document.slug}</span>
                              {" · "}
                              {item.community.name}
                              {" · "}
                              {item.author.username},{" "}
                              <time dateTime={item.createdAt}>{formatDate(item.createdAt)}</time>
                            </p>
                            <p
                              className="mt-1 text-[13px] leading-[18px]"
                              style={{
                                color: expired || soon ? "var(--warning)" : "var(--muted)",
                                fontWeight: soon ? 600 : 400,
                              }}
                            >
                              {expired ? "Срок голосования вышел · " : "Голосование до "}
                              <time dateTime={item.expiresAt}>{formatDate(item.expiresAt)}</time>
                            </p>
                          </div>
                          <span className="badge vote-pending shrink-0">
                            <CircleDashed size={14} aria-hidden />
                            Ожидает ваш голос
                          </span>
                        </div>
                        <div className="mt-3 max-w-[420px]">
                          <Tally tally={item.tally} />
                        </div>
                      </article>
                    );
                  })}
                </div>
              )}

              {pending.moreError && (
                <p className="field-error mt-2" role="alert">
                  Не удалось подгрузить ещё.{" "}
                  <button
                    type="button"
                    className="btn btn-ghost"
                    style={{ minHeight: "auto", padding: "0 4px" }}
                    onClick={loadMorePending}
                  >
                    Повторить
                  </button>
                </p>
              )}

              {pending.status === "ready" &&
                pending.page < pending.totalPages &&
                !pending.moreError && (
                  <button
                    type="button"
                    className="btn btn-secondary mt-4"
                    disabled={pending.loadingMore}
                    aria-busy={pending.loadingMore}
                    onClick={loadMorePending}
                  >
                    {pending.loadingMore ? "Загружаем…" : "Показать ещё"}
                  </button>
                )}
            </section>

            {/* My proposals */}
            <section id="mine" className="mt-12 scroll-mt-16" aria-labelledby="mine-title">
              <div className="flex flex-wrap items-center gap-2">
                <h2 id="mine-title" className="text-[18px] font-semibold leading-[24px]">
                  Мои предложения
                </h2>
                {mine.status === "ready" && (
                  <span className="badge role-contributor">{mine.totalCount}</span>
                )}
              </div>
              <p className="muted mt-1">
                Все статусы: открытые, принятые, отклонённые и остальные
                закрытые.
              </p>

              {mine.status === "loading" && (
                <>
                  <span className="sr-only" role="status">Загружаем ваши предложения</span>
                  <SectionSkeleton />
                </>
              )}

              {mine.status === "error" && (
                <SectionError onRetry={retryMine} />
              )}

              {mine.status === "ready" && mine.items.length === 0 && (
                <p className="py-8 text-center leading-[20px]" style={{ color: "var(--muted)" }}>
                  Вы ещё не создавали предложений.
                </p>
              )}

              {mine.items.length > 0 && (
                <div className="mt-4" style={{ borderTop: "1px solid var(--border)" }}>
                  {mine.items.map((item) => {
                    const statusNum = toCount(item.status);
                    const isOpen = statusNum === 0;
                    return (
                      <article
                        key={item.proposalId}
                        className="py-4"
                        style={{ borderBottom: "1px solid var(--border)" }}
                      >
                        <div className="flex flex-wrap items-start justify-between gap-3">
                          <div className="min-w-0 max-w-[68ch]">
                            <h3 className="text-[15px] font-semibold leading-[22px]">
                              {item.title}
                            </h3>
                            {item.description && (
                              <p className="mt-1 line-clamp-2 leading-[20px]" style={{ color: "var(--muted)" }}>
                                {item.description}
                              </p>
                            )}
                            <p className="muted mt-2">
                              <span className="mono">{item.document.slug}</span>
                              {" · "}
                              {item.community.name}
                              {" · "}
                              <time dateTime={item.createdAt}>{formatDate(item.createdAt)}</time>
                              {" · "}
                              {isOpen ? (
                                <>
                                  до{" "}
                                  <time dateTime={item.expiresAt}>{formatDate(item.expiresAt)}</time>
                                </>
                              ) : item.closedAt ? (
                                <>
                                  закрыто{" "}
                                  <time dateTime={item.closedAt}>{formatDate(item.closedAt)}</time>
                                </>
                              ) : (
                                "закрыто"
                              )}
                            </p>
                          </div>
                          <StatusBadge status={item.status} />
                        </div>
                        <div className="mt-3 max-w-[420px]">
                          <Tally tally={item.tally} />
                        </div>
                      </article>
                    );
                  })}
                </div>
              )}

              {mine.moreError && (
                <p className="field-error mt-2" role="alert">
                  Не удалось подгрузить ещё.{" "}
                  <button
                    type="button"
                    className="btn btn-ghost"
                    style={{ minHeight: "auto", padding: "0 4px" }}
                    onClick={loadMoreMine}
                  >
                    Повторить
                  </button>
                </p>
              )}

              {mine.status === "ready" &&
                mine.page < mine.totalPages &&
                !mine.moreError && (
                  <button
                    type="button"
                    className="btn btn-secondary mt-4"
                    disabled={mine.loadingMore}
                    aria-busy={mine.loadingMore}
                    onClick={loadMoreMine}
                  >
                    {mine.loadingMore ? "Загружаем…" : "Показать ещё"}
                  </button>
                )}
            </section>
          </>
        )}
      </main>
    </div>
  );
}
