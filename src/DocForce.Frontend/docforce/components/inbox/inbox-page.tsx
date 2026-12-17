"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import {
  AlarmClock,
  CircleAlert,
  CircleDashed,
  History,
} from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import { VoteTally } from "@/components/proposals/vote-tally";
import type {
  CommunityListItemDTO,
  PagedResult,
  PendingVoteListItem,
  UserDTO,
} from "@/lib/api-types";
import { toCount } from "@/lib/api-types";
import { daysLeftText, formatDate } from "@/lib/format-date";

const PAGE_SIZE = 20;

async function fetchJsonOrThrow<T>(path: string): Promise<T> {
  const response = await fetch(path);
  if (!response.ok) {
    const error = new Error(`Request failed: ${response.status}`) as Error & {
      status?: number;
    };
    error.status = response.status;
    throw error;
  }
  return (await response.json()) as T;
}

function errorStatus(error: unknown): number | undefined {
  return (error as { status?: number } | null)?.status;
}

function isUrgent(iso: string): boolean {
  const time = new Date(iso).getTime();
  if (Number.isNaN(time)) return false;
  const hours = (time - Date.now()) / 3_600_000;
  return hours >= 0 && hours < 24;
}

export function InboxPage({
  communityId: initialCommunityId,
}: {
  communityId?: string;
}) {
  const router = useRouter();

  const [me, setMe] = useState<UserDTO | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);
  const [communities, setCommunities] = useState<CommunityListItemDTO[]>([]);

  // Страница сбрасывается сменой фильтра без эффектов: храним пару
  // (communityId, page), неактуальная пара читается как страница 1.
  const [pageState, setPageState] = useState<{
    communityId: string | null;
    page: number;
  }>({ communityId: initialCommunityId ?? null, page: 1 });
  const page =
    pageState.communityId === (initialCommunityId ?? null) ? pageState.page : 1;

  useEffect(() => {
    let cancelled = false;
    void fetch("/api/users/me")
      .then(async (response) => {
        if (cancelled) return;
        if (response.status === 401) setSessionExpired(true);
        else if (response.ok) setMe((await response.json()) as UserDTO);
      })
      .catch(() => {
        // Шапка без имени — не критично.
      });
    return () => {
      cancelled = true;
    };
  }, []);

  useEffect(() => {
    let cancelled = false;
    void fetchJsonOrThrow<PagedResult<CommunityListItemDTO>>(
      "/api/communities?page=1&pageSize=100",
    )
      .then((data) => {
        if (!cancelled) setCommunities(data.items);
      })
      .catch(() => {
        // Селект просто останется с «Все сообщества».
      });
    return () => {
      cancelled = true;
    };
  }, []);

  const communityId = initialCommunityId ?? null;

  const pendingQuery = useQuery({
    queryKey: [
      "me",
      "pending-votes",
      { communityId, page, pageSize: PAGE_SIZE },
    ],
    queryFn: () =>
      fetchJsonOrThrow<PagedResult<PendingVoteListItem>>(
        `/api/users/me/pending-votes?${communityId ? `communityId=${encodeURIComponent(communityId)}&` : ""}page=${page}&pageSize=${PAGE_SIZE}`,
      ),
  });

  const items = pendingQuery.data?.items ?? [];
  const totalPages = toCount(pendingQuery.data?.totalPages) || 1;
  const totalCount = toCount(pendingQuery.data?.totalCount);
  const queryErrorStatus = pendingQuery.isError
    ? errorStatus(pendingQuery.error)
    : undefined;

  if (queryErrorStatus === 401 && !sessionExpired) {
    // Сессия могла истечь между рендером и запросом.
    queueMicrotask(() => setSessionExpired(true));
  }

  function onCommunityChange(value: string) {
    if (value) {
      router.replace(`/inbox?community=${encodeURIComponent(value)}`, {
        scroll: false,
      });
    } else {
      router.replace("/inbox", { scroll: false });
    }
  }

  const selectedKnown =
    !communityId || communities.some((c) => c.id === communityId);

  return (
    <div
      className="min-h-screen"
      style={{ background: "var(--bg)", color: "var(--text)" }}
    >
      <AppHeader username={me?.username ?? null} />

      <main className="mx-auto max-w-[820px] px-4 pb-16 pt-12 md:px-8">
        {sessionExpired ? (
          <div className="mx-auto max-w-[480px] py-16 text-center">
            <h1 className="text-[24px] font-semibold leading-[30px]">
              Сессия истекла
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Войдите снова, чтобы увидеть предложения для голосования.
            </p>
            <Link href="/login" className="btn btn-primary mt-6">
              Войти
            </Link>
          </div>
        ) : (
          <>
            <div className="flex flex-wrap items-start justify-between gap-4">
              <div>
                <h1 className="flex flex-wrap items-center gap-2 text-[24px] font-semibold leading-[30px]">
                  Ждут вашего голоса
                  {pendingQuery.isSuccess && totalCount > 0 && (
                    <span className="badge vote-pending">
                      <CircleDashed size={14} aria-hidden />
                      {totalCount}
                    </span>
                  )}
                </h1>
                <p className="muted mt-2">
                  Все открытые предложения из ваших сообществ, где ваш голос
                  ещё не отдан. Сначала — самые срочные.
                </p>
              </div>

              <div>
                <label className="label" htmlFor="inbox-community">
                  Сообщество
                </label>
                <select
                  id="inbox-community"
                  className="input"
                  style={{ width: "auto", minWidth: "200px" }}
                  value={communityId ?? ""}
                  onChange={(event) => onCommunityChange(event.target.value)}
                >
                  <option value="">Все сообщества</option>
                  {!selectedKnown && communityId && (
                    <option value={communityId}>
                      {communityId.slice(0, 8)}…
                    </option>
                  )}
                  {communities.map((community) => (
                    <option key={community.id} value={community.id}>
                      {community.name}
                    </option>
                  ))}
                </select>
              </div>
            </div>

            <div className="mt-8">
              {pendingQuery.isPending && (
                <>
                  <span className="sr-only" role="status">
                    Загружаем предложения для голосования
                  </span>
                  <div aria-hidden className="space-y-4">
                    <div className="skeleton w-full" style={{ height: "128px" }} />
                    <div className="skeleton w-full" style={{ height: "128px" }} />
                    <div className="skeleton w-full" style={{ height: "128px" }} />
                  </div>
                </>
              )}

              {pendingQuery.isError && (
                <p
                  className="notice notice-error flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
                  role="alert"
                >
                  <span className="flex items-start gap-2">
                    <CircleAlert
                      size={16}
                      aria-hidden
                      className="mt-[1px] shrink-0"
                    />
                    Не удалось загрузить предложения. Попробуйте ещё раз.
                  </span>
                  <button
                    type="button"
                    className="btn btn-secondary"
                    onClick={() => void pendingQuery.refetch()}
                  >
                    Повторить
                  </button>
                </p>
              )}

              {pendingQuery.isSuccess && items.length === 0 && (
                <p
                  className="py-8 text-center leading-[20px]"
                  style={{ color: "var(--muted)" }}
                  role="status"
                >
                  Сейчас ничего не ждёт вашего голоса
                </p>
              )}

              {items.length > 0 && (
                <div className="space-y-4">
                  {items.map((item) => {
                    const documentHref = `/c/${item.community.id}/d/${item.document.slug}`;
                    const urgent = isUrgent(item.expiresAt);
                    const total =
                      toCount(item.tally.approved) +
                      toCount(item.tally.pending) +
                      toCount(item.tally.rejected);
                    return (
                      <article key={item.proposalId} className="card">
                        <div className="flex flex-wrap items-start justify-between gap-3">
                          <div className="min-w-0 max-w-[68ch]">
                            <h2 className="text-[15px] font-semibold leading-[22px]">
                              <Link
                                href={`/proposals/${item.proposalId}`}
                                className="break-words hover:underline"
                                style={{ color: "inherit" }}
                              >
                                {item.title}
                              </Link>
                            </h2>

                            {item.description && (
                              <p
                                className="mt-1 line-clamp-2 leading-[20px]"
                                style={{ color: "var(--muted)" }}
                              >
                                {item.description}
                              </p>
                            )}

                            <p className="muted mt-2">
                              {item.community.name}
                              {" / "}
                              <Link
                                href={documentHref}
                                className="mono hover:underline"
                                style={{ color: "inherit" }}
                              >
                                {item.document.slug}
                              </Link>
                              {" · "}
                              {item.author.username},{" "}
                              <time dateTime={item.createdAt}>
                                {formatDate(item.createdAt)}
                              </time>
                            </p>

                            <p className="mt-1 flex flex-wrap items-center gap-2 text-[13px] leading-[18px]">
                              <span
                                style={
                                  urgent
                                    ? {
                                        color: "var(--warning)",
                                        fontWeight: 600,
                                      }
                                    : { color: "var(--muted)" }
                                }
                              >
                                {daysLeftText(item.expiresAt)} · до{" "}
                                <time dateTime={item.expiresAt}>
                                  {formatDate(item.expiresAt)}
                                </time>
                              </span>
                              {urgent && (
                                <span className="badge status-expired">
                                  <AlarmClock size={14} aria-hidden />
                                  Срочно: осталось меньше дня
                                </span>
                              )}
                            </p>

                            {item.isBaseOutdated && (
                              <p
                                className="mt-2 flex items-start gap-2 text-[13px] leading-[18px]"
                                style={{ color: "var(--warning)" }}
                                role="status"
                              >
                                <History
                                  size={14}
                                  aria-hidden
                                  className="mt-[2px] shrink-0"
                                />
                                <span>
                                  Страница уже изменилась, правка, скорее
                                  всего, станет неактуальной
                                </span>
                              </p>
                            )}
                          </div>

                          <div className="w-full shrink-0 sm:w-[220px]">
                            <p className="text-[13px] leading-[18px]" style={{ color: "var(--muted)" }}>
                              Одобрили {toCount(item.tally.approved)} из {total}
                            </p>
                            <div className="mt-2">
                              <VoteTally tally={item.tally} />
                            </div>
                          </div>
                        </div>
                      </article>
                    );
                  })}
                </div>
              )}

              {pendingQuery.isSuccess && totalPages > 1 && (
                <nav
                  className="mt-6 flex flex-wrap items-center gap-3"
                  aria-label="Страницы входящих"
                >
                  <button
                    type="button"
                    className="btn btn-secondary"
                    disabled={page <= 1}
                    onClick={() =>
                      setPageState({ communityId, page: page - 1 })
                    }
                  >
                    Назад
                  </button>
                  <span className="muted" role="status">
                    Страница {page} из {totalPages}
                  </span>
                  <button
                    type="button"
                    className="btn btn-secondary"
                    disabled={page >= totalPages}
                    onClick={() =>
                      setPageState({ communityId, page: page + 1 })
                    }
                  >
                    Вперёд
                  </button>
                </nav>
              )}
            </div>
          </>
        )}
      </main>
    </div>
  );
}
