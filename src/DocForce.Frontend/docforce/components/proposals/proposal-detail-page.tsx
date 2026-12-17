"use client";

import { useEffect, useRef, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ArrowLeft,
  CircleAlert,
  CircleCheck,
  CircleDashed,
  CircleX,
  Clock,
  History,
  Undo2,
  UserMinus,
  type LucideIcon,
} from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import { MarkdownContent } from "@/components/documents/markdown-content";
import { StatusBadge } from "@/components/proposals/status-badge";
import { VoteTally } from "@/components/proposals/vote-tally";
import { NETWORK_ERROR_TEXT, type ProblemDetails } from "@/lib/auth-client";
import type {
  ProposalDetailDTO,
  ProposalVoteDTO,
  UserDTO,
} from "@/lib/api-types";
import { toCount, VOTE_DECISION } from "@/lib/api-types";
import { daysLeftText, formatDate, isExpired, isExpiringSoon } from "@/lib/format-date";

const STATUS_OPEN = 0;
const STATUS_APPROVED = 1;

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

function fullDateTime(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return iso.slice(0, 10);
  return new Intl.DateTimeFormat("ru-RU", {
    day: "numeric",
    month: "long",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  }).format(date);
}

function decisionInfo(decision: number): {
  label: string;
  className: string;
  icon: LucideIcon;
} {
  if (decision === VOTE_DECISION.Approve) {
    return { label: "Одобрил", className: "vote-approve", icon: CircleCheck };
  }
  if (decision === VOTE_DECISION.Reject) {
    return { label: "Отклонил", className: "vote-reject", icon: CircleX };
  }
  return { label: "Ожидает", className: "vote-pending", icon: CircleDashed };
}

/** Текст ошибки действия по коду проблемы backend, без сырых стеков. */
function actionErrorText(
  status: number,
  problem: ProblemDetails | null,
  forbiddenText: string,
): string {
  const code = `${problem?.title ?? ""} ${problem?.detail ?? ""}`;
  if (code.includes("Document.NotFound")) {
    return "Не удалось найти документ предложения. Попробуйте обновить страницу";
  }
  if (status === 502) return NETWORK_ERROR_TEXT;
  if (status === 403) return forbiddenText;
  if (status === 404) return "Предложение не найдено или у вас нет к нему доступа";
  if (code.includes("AlreadyVoted")) return "Ваш голос уже учтён, изменить его нельзя";
  if (code.includes("NotOpen")) return "Предложение уже закрыто";
  if (code.includes("Expired")) return "Срок голосования вышел";
  if (code.includes("NoVoter")) return "Пользователь не числится голосующим по этому предложению";
  if (code.includes("InvalidDecision")) return "Некорректное решение голосования";
  if (code.includes("NotAuthor")) return "Отозвать предложение может только его автор";
  if (code.includes("NotOwner")) return forbiddenText;

  if (status === 409) return "Предложение уже закрыто или ваш голос уже учтён";
  if (problem?.detail && problem.detail.length <= 160) return problem.detail;
  return "Не удалось выполнить действие. Попробуйте ещё раз";
}

async function readProblem(response: Response): Promise<ProblemDetails | null> {
  try {
    return (await response.json()) as ProblemDetails;
  } catch {
    return null;
  }
}

export function ProposalDetailPage({ proposalId }: { proposalId: string }) {
  const router = useRouter();
  const queryClient = useQueryClient();

  const approveDialogRef = useRef<HTMLDialogElement>(null);
  const approveCancelRef = useRef<HTMLButtonElement>(null);
  const rejectDialogRef = useRef<HTMLDialogElement>(null);
  const rejectCommentRef = useRef<HTMLTextAreaElement>(null);
  const withdrawDialogRef = useRef<HTMLDialogElement>(null);
  const withdrawCancelRef = useRef<HTMLButtonElement>(null);
  const removeDialogRef = useRef<HTMLDialogElement>(null);
  const removeCancelRef = useRef<HTMLButtonElement>(null);

  const [me, setMe] = useState<UserDTO | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);

  const [approveOpen, setApproveOpen] = useState(false);
  const [rejectOpen, setRejectOpen] = useState(false);
  const [withdrawOpen, setWithdrawOpen] = useState(false);
  const [removeOpen, setRemoveOpen] = useState(false);
  const [removeTarget, setRemoveTarget] = useState<ProposalVoteDTO | null>(null);
  const [comment, setComment] = useState("");
  const [actionPending, setActionPending] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);
  const [justVoted, setJustVoted] = useState(false);
  const [nextPending, setNextPending] = useState(false);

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

  const proposalQuery = useQuery({
    queryKey: ["proposal", proposalId],
    retry: false,
    queryFn: () =>
      fetchJsonOrThrow<ProposalDetailDTO>(
        `/api/proposals/${encodeURIComponent(proposalId)}`,
      ),
  });

  const proposal = proposalQuery.data ?? null;
  const status = proposal ? toCount(proposal.status) : null;
  const docId = proposal?.document.id ?? "";
  const documentHref = proposal
    ? `/c/${proposal.document.communityId}/d/${proposal.document.slug}`
    : null;

  const queryErrorStatus = proposalQuery.isError
    ? errorStatus(proposalQuery.error)
    : undefined;

  useEffect(() => {
    const dialog = approveDialogRef.current;
    if (dialog && approveOpen && !dialog.open) {
      dialog.showModal();
      approveCancelRef.current?.focus();
    }
  }, [approveOpen]);

  useEffect(() => {
    const dialog = rejectDialogRef.current;
    if (dialog && rejectOpen && !dialog.open) {
      dialog.showModal();
      rejectCommentRef.current?.focus();
    }
  }, [rejectOpen]);

  useEffect(() => {
    const dialog = withdrawDialogRef.current;
    if (dialog && withdrawOpen && !dialog.open) {
      dialog.showModal();
      withdrawCancelRef.current?.focus();
    }
  }, [withdrawOpen]);

  useEffect(() => {
    const dialog = removeDialogRef.current;
    if (dialog && removeOpen && !dialog.open) {
      dialog.showModal();
      removeCancelRef.current?.focus();
    }
  }, [removeOpen]);

  function openDialog(kind: "approve" | "reject" | "withdraw" | "remove") {
    setActionError(null);
    setComment("");
    if (kind === "approve") setApproveOpen(true);
    else if (kind === "reject") setRejectOpen(true);
    else if (kind === "withdraw") setWithdrawOpen(true);
    else setRemoveOpen(true);
  }

  function closeDialogs() {
    approveDialogRef.current?.close();
    rejectDialogRef.current?.close();
    withdrawDialogRef.current?.close();
    removeDialogRef.current?.close();
    setApproveOpen(false);
    setRejectOpen(false);
    setWithdrawOpen(false);
    setRemoveOpen(false);
    setRemoveTarget(null);
    setComment("");
    setActionError(null);
  }

  async function invalidateAfterAction() {
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: ["proposal", proposalId] }),
      docId
        ? queryClient.invalidateQueries({ queryKey: ["document", docId] })
        : Promise.resolve(),
      queryClient.invalidateQueries({ queryKey: ["proposals"] }),
      queryClient.invalidateQueries({ queryKey: ["my-proposals"] }),
      queryClient.invalidateQueries({ queryKey: ["pending-votes"] }),
      // Бейдж в шапке и список /inbox (ключи ['me', 'pending-votes', ...]).
      queryClient.invalidateQueries({ queryKey: ["me", "pending-votes"] }),
    ]);
  }

  async function handleActionResponse(
    response: Response,
    forbiddenText: string,
  ): Promise<boolean> {
    if (response.ok) {
      closeDialogs();
      await invalidateAfterAction();
      return true;
    }
    if (response.status === 401) {
      closeDialogs();
      setSessionExpired(true);
      return false;
    }
    const problem = await readProblem(response);
    setActionError(actionErrorText(response.status, problem, forbiddenText));
    return false;
  }

  async function submitVote(decision: number) {
    if (decision === VOTE_DECISION.Reject && !comment.trim()) {
      setActionError("Напишите комментарий, почему отклоняете предложение");
      rejectCommentRef.current?.focus();
      return;
    }
    setActionError(null);
    setActionPending(true);
    let response: Response;
    try {
      response = await fetch(
        `/api/proposals/${encodeURIComponent(proposalId)}/votes`,
        {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({
            decision,
            comment: comment.trim() || null,
          }),
        },
      );
    } catch {
      setActionPending(false);
      setActionError(NETWORK_ERROR_TEXT);
      return;
    }
    setActionPending(false);
    const ok = await handleActionResponse(
      response,
      "У вас нет прав голосовать по этому предложению",
    );
    if (ok) setJustVoted(true);
  }

  async function goNextProposal() {
    setNextPending(true);
    try {
      const response = await fetch(
        "/api/users/me/pending-votes?page=1&pageSize=1",
        { cache: "no-store" },
      );
      if (response.ok) {
        const data = (await response.json()) as {
          items?: { proposalId: string }[];
        };
        const next = data.items?.[0];
        if (next) {
          router.push(`/proposals/${next.proposalId}`);
          router.refresh();
          return;
        }
      }
    } catch {
      // Fall through на /inbox.
    }
    setNextPending(false);
    router.push("/inbox");
    router.refresh();
  }

  async function submitWithdraw() {
    setActionError(null);
    setActionPending(true);
    let response: Response;
    try {
      response = await fetch(
        `/api/proposals/${encodeURIComponent(proposalId)}/withdraw`,
        { method: "POST" },
      );
    } catch {
      setActionPending(false);
      setActionError(NETWORK_ERROR_TEXT);
      return;
    }
    setActionPending(false);
    await handleActionResponse(response, "Отозвать предложение может только его автор");
  }

  async function submitRemoveVoter() {
    if (!removeTarget) return;
    setActionError(null);
    setActionPending(true);
    let response: Response;
    try {
      response = await fetch(
        `/api/proposals/${encodeURIComponent(proposalId)}/voters/${encodeURIComponent(removeTarget.user.id)}`,
        { method: "DELETE" },
      );
    } catch {
      setActionPending(false);
      setActionError(NETWORK_ERROR_TEXT);
      return;
    }
    setActionPending(false);
    await handleActionResponse(
      response,
      "Снять голосующего может только владелец сообщества",
    );
  }

  const isOpen = status === STATUS_OPEN;
  const expiredByTime = proposal ? isExpired(proposal.expiresAt) : false;
  const soon = proposal ? !expiredByTime && isExpiringSoon(proposal.expiresAt) : false;
  const myVote =
    proposal && proposal.myVote !== null && proposal.myVote !== undefined
      ? toCount(proposal.myVote)
      : null;
  const canVoteNow = Boolean(
    proposal &&
      proposal.permissions.canVote &&
      isOpen &&
      !expiredByTime &&
      myVote === VOTE_DECISION.Pending,
  );
  const canWithdrawNow = Boolean(
    proposal && proposal.permissions.canWithdraw && isOpen,
  );
  const canRemoveVoters = Boolean(proposal?.permissions.canRemoveVoters);

  return (
    <div
      className="min-h-screen"
      style={{ background: "var(--bg)", color: "var(--text)" }}
    >
      <AppHeader username={me?.username ?? null} />

      <main className="mx-auto max-w-[1120px] px-4 pb-16 pt-12 md:px-8">
        {documentHref && (
          <Link
            href={documentHref}
            className="inline-flex items-center gap-2 text-[13px] leading-[18px]"
            style={{ color: "var(--muted)" }}
          >
            <ArrowLeft size={16} aria-hidden />
            К документу
          </Link>
        )}

        {sessionExpired || queryErrorStatus === 401 ? (
          <div className="mx-auto max-w-[480px] py-16 text-center">
            <h1 className="text-[24px] font-semibold leading-[30px]">
              Сессия истекла
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Войдите снова, чтобы открыть предложение.
            </p>
            <Link href="/login" className="btn btn-primary mt-6">
              Войти
            </Link>
          </div>
        ) : proposalQuery.isPending ? (
          <div aria-hidden className="mt-8 space-y-4">
            <span className="sr-only" role="status">
              Загружаем предложение
            </span>
            <div className="skeleton w-2/3" style={{ height: "30px" }} />
            <div className="skeleton w-1/3" />
            <div className="grid gap-4 lg:grid-cols-2">
              <div className="skeleton w-full" style={{ height: "240px" }} />
              <div className="skeleton w-full" style={{ height: "240px" }} />
            </div>
            <div className="skeleton w-full" style={{ height: "140px" }} />
          </div>
        ) : queryErrorStatus === 404 ? (
          <div className="mx-auto max-w-[480px] py-16 text-center">
            <h1 className="text-[24px] font-semibold leading-[30px]">
              Предложение не найдено
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Предложение не найдено или у вас нет к нему доступа.
            </p>
            <Link href="/home" className="btn btn-secondary mt-6">
              На главную
            </Link>
          </div>
        ) : queryErrorStatus === 403 ? (
          <div className="mx-auto max-w-[480px] py-16 text-center">
            <h1 className="text-[24px] font-semibold leading-[30px]">
              Нет доступа
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              У вас нет доступа к этому предложению.
            </p>
            <Link href="/home" className="btn btn-secondary mt-6">
              На главную
            </Link>
          </div>
        ) : proposalQuery.isError || !proposal ? (
          <p
            className="notice notice-error mt-8 flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
            role="alert"
          >
            <span className="flex items-start gap-2">
              <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
              Не удалось загрузить предложение. Попробуйте ещё раз.
            </span>
            <button
              type="button"
              className="btn btn-secondary"
              onClick={() => void proposalQuery.refetch()}
            >
              Повторить
            </button>
          </p>
        ) : (
          <>
            <div className="mt-4 flex flex-wrap items-start justify-between gap-4">
              <div className="min-w-0 max-w-[68ch]">
                <h1 className="break-words text-[24px] font-semibold leading-[30px]">
                  {proposal.title}
                </h1>
                <p className="mt-2 flex flex-wrap items-center gap-2">
                  <StatusBadge status={proposal.status} />
                  {proposal.isBaseOutdated && (
                    <span className="badge status-outdated">
                      <History size={14} aria-hidden />
                      Основание устарело
                    </span>
                  )}
                </p>
                <p className="muted mt-2">
                  {proposal.author.username} · создан{" "}
                  <time
                    dateTime={proposal.createdAt}
                    title={fullDateTime(proposal.createdAt)}
                  >
                    {formatDate(proposal.createdAt)}
                  </time>
                  {" · голосование до "}
                  <time
                    dateTime={proposal.expiresAt}
                    title={fullDateTime(proposal.expiresAt)}
                    style={
                      expiredByTime || soon
                        ? { color: "var(--warning)", fontWeight: 600 }
                        : undefined
                    }
                  >
                    {formatDate(proposal.expiresAt)}
                  </time>
                  {isOpen && ` (${daysLeftText(proposal.expiresAt)})`}
                  {proposal.closedAt && (
                    <>
                      {" · закрыто "}
                      <time
                        dateTime={proposal.closedAt}
                        title={fullDateTime(proposal.closedAt)}
                      >
                        {formatDate(proposal.closedAt)}
                      </time>
                    </>
                  )}
                </p>
                {proposal.description && (
                  <p className="mt-3 leading-[20px]">{proposal.description}</p>
                )}
              </div>

              <div className="flex flex-wrap items-center gap-2">
                {canVoteNow && (
                  <>
                    <button
                      type="button"
                      className="btn btn-primary"
                      onClick={() => openDialog("approve")}
                    >
                      <CircleCheck size={16} aria-hidden />
                      Одобрить
                    </button>
                    <button
                      type="button"
                      className="btn btn-danger"
                      onClick={() => openDialog("reject")}
                    >
                      <CircleX size={16} aria-hidden />
                      Отклонить
                    </button>
                  </>
                )}
                {canWithdrawNow && (
                  <button
                    type="button"
                    className="btn btn-secondary"
                    onClick={() => openDialog("withdraw")}
                  >
                    <Undo2 size={16} aria-hidden />
                    Отозвать
                  </button>
                )}
              </div>
            </div>

            {myVote !== null &&
              myVote !== VOTE_DECISION.Pending &&
              proposal.permissions.canVote === false && (
                <p className="muted mt-2">
                  Ваш голос учтён:{" "}
                  {myVote === VOTE_DECISION.Approve ? "одобрено" : "отклонено"}.
                  Изменить голос нельзя.
                </p>
              )}

            {justVoted && (
              <div
                className="notice mt-4 flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
                role="status"
                style={{
                  background: "var(--success-soft)",
                  borderColor: "var(--success)",
                }}
              >
                <span className="flex items-start gap-2">
                  <CircleCheck size={16} aria-hidden className="mt-[1px] shrink-0" />
                  <span>Ваш голос учтён.</span>
                </span>
                <button
                  type="button"
                  className="btn btn-primary"
                  disabled={nextPending}
                  aria-busy={nextPending}
                  onClick={() => void goNextProposal()}
                >
                  {nextPending ? "Ищем следующее…" : "Следующее предложение"}
                </button>
              </div>
            )}

            {status === STATUS_APPROVED && proposal.resultingVersion && (
              <p
                className="notice mt-6 flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
                role="status"
                style={{
                  background: "var(--success-soft)",
                  borderColor: "var(--success)",
                }}
              >
                <span className="flex items-start gap-2">
                  <CircleCheck size={16} aria-hidden className="mt-[1px] shrink-0" />
                  <span>
                    <strong>
                      Принято: создана версия{" "}
                      {toCount(proposal.resultingVersion.version)}
                    </strong>
                    . Страница документа уже показывает новый текст.
                  </span>
                </span>
                {documentHref && (
                  <Link
                    href={`${documentHref}?v=${toCount(proposal.resultingVersion.version)}`}
                    className="btn btn-secondary"
                  >
                    Открыть версию
                  </Link>
                )}
              </p>
            )}

            {proposal.isBaseOutdated && (
              <p
                className="notice mt-6 flex items-start gap-2 text-[13px] leading-[18px]"
                role="status"
                style={{
                  background: "var(--warning-soft)",
                  borderColor: "var(--warning)",
                }}
              >
                <History size={16} aria-hidden className="mt-[1px] shrink-0" />
                <span>
                  Предупреждение: основание устарело. Предложение написано на
                  версии {toCount(proposal.baseVersion.version)}, а страница
                  уже обновлена до версии{" "}
                  {toCount(proposal.currentVersionNumber)}. Принятие такого
                  предложения может быть недоступно.
                </span>
              </p>
            )}

            <section className="mt-10" aria-labelledby="diff-title">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <h2
                  id="diff-title"
                  className="text-[18px] font-semibold leading-[24px]"
                >
                  Сравнение версий
                </h2>
                <span className="muted flex items-center gap-2">
                  <Clock size={14} aria-hidden />
                  База против предлагаемого текста
                </span>
              </div>

              <div className="mt-4 grid gap-4 lg:grid-cols-2">
                <article className="card min-w-0" aria-labelledby="diff-base-title">
                  <h3
                    id="diff-base-title"
                    className="flex flex-wrap items-center gap-2 text-[15px] font-semibold leading-[22px]"
                  >
                    Было{" "}
                    <span className="mono muted">
                      v{toCount(proposal.baseVersion.version)}
                    </span>
                  </h3>
                  <p className="muted mt-1">{proposal.baseVersion.title}</p>
                  <div className="mt-4">
                    <MarkdownContent markdown={proposal.baseVersion.content} />
                  </div>
                </article>

                <article
                  className="card min-w-0"
                  aria-labelledby="diff-proposed-title"
                >
                  <h3
                    id="diff-proposed-title"
                    className="flex flex-wrap items-center gap-2 text-[15px] font-semibold leading-[22px]"
                  >
                    Стало{" "}
                    <span className="badge status-open">предложение</span>
                  </h3>
                  <p className="muted mt-1">{proposal.title}</p>
                  <div className="mt-4">
                    <MarkdownContent markdown={proposal.content} />
                  </div>
                </article>
              </div>
            </section>

            <section className="mt-10" aria-labelledby="votes-title">
              <div className="flex flex-wrap items-center gap-2">
                <h2
                  id="votes-title"
                  className="text-[18px] font-semibold leading-[24px]"
                >
                  Голоса
                </h2>
                <span className="badge role-contributor">
                  Одобрили {toCount(proposal.tally.approved)} из{" "}
                  {toCount(proposal.tally.approved) +
                    toCount(proposal.tally.pending) +
                    toCount(proposal.tally.rejected)}
                </span>
              </div>

              <div className="mt-3 max-w-[560px]">
                <VoteTally tally={proposal.tally} />
              </div>

              {proposal.votes.length === 0 ? (
                <p className="muted mt-4">Голосующие не зафиксированы.</p>
              ) : (
                <div
                  className="mt-4"
                  style={{ borderTop: "1px solid var(--border)" }}
                >
                  {proposal.votes.map((vote) => {
                    const decision = toCount(vote.decision);
                    const info = decisionInfo(decision);
                    const Icon = info.icon;
                    const isSelf = !!me && vote.user.id === me.id;
                    const showRemove =
                      canRemoveVoters && decision === VOTE_DECISION.Pending;
                    return (
                      <article
                        key={vote.user.id}
                        className="flex flex-wrap items-start justify-between gap-3 py-3"
                        style={{ borderBottom: "1px solid var(--border)" }}
                      >
                        <div className="flex min-w-0 items-start gap-3">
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
                            {vote.user.username.charAt(0)}
                          </span>
                          <div className="min-w-0">
                            <p className="flex flex-wrap items-center gap-2">
                              <span
                                className="truncate font-medium"
                                title={vote.user.username}
                              >
                                {vote.user.username}
                              </span>
                              {isSelf && (
                                <span className="badge role-contributor">Вы</span>
                              )}
                              <span className={`badge ${info.className}`}>
                                <Icon size={14} aria-hidden />
                                {info.label}
                              </span>
                              {vote.decidedAt && decision !== VOTE_DECISION.Pending && (
                                <time
                                  className="muted"
                                  dateTime={vote.decidedAt}
                                  title={fullDateTime(vote.decidedAt)}
                                >
                                  {formatDate(vote.decidedAt)}
                                </time>
                              )}
                            </p>
                            {vote.comment && (
                              <p className="muted mt-1">«{vote.comment}»</p>
                            )}
                          </div>
                        </div>

                        {showRemove && (
                          <button
                            type="button"
                            className="btn btn-ghost shrink-0"
                            onClick={() => {
                              setRemoveTarget(vote);
                              openDialog("remove");
                            }}
                          >
                            <UserMinus size={16} aria-hidden />
                            Снять голосующего
                          </button>
                        )}
                      </article>
                    );
                  })}
                </div>
              )}
            </section>
          </>
        )}
      </main>

      <dialog
        ref={approveDialogRef}
        className="modal"
        aria-labelledby="approve-title"
        onClose={() => setApproveOpen(false)}
      >
        <h2
          id="approve-title"
          className="flex items-start gap-2 text-[18px] font-semibold leading-[24px]"
        >
          <CircleCheck size={20} aria-hidden className="mt-[2px] shrink-0" />
          Одобрить предложение?
        </h2>
        <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
          Ваш голос окончательный — изменить его после отправки нельзя. Если
          все голосующие одобрят, будет создана новая версия страницы.
        </p>

        {actionError && (
          <p className="field-error mt-4" role="alert">
            {actionError}
          </p>
        )}

        <div className="mt-4">
          <label className="label" htmlFor="approve-comment">
            Комментарий{" "}
            <span style={{ color: "var(--muted)", fontWeight: 400 }}>
              (необязательно)
            </span>
          </label>
          <textarea
            id="approve-comment"
            className="input"
            rows={3}
            value={comment}
            onChange={(event) => setComment(event.target.value)}
            placeholder="Почему поддерживаете правку"
            disabled={actionPending}
          />
        </div>

        <div className="modal-actions">
          <button
            ref={approveCancelRef}
            type="button"
            className="btn btn-ghost"
            disabled={actionPending}
            onClick={closeDialogs}
          >
            Отмена
          </button>
          <button
            type="button"
            className="btn btn-primary"
            disabled={actionPending}
            aria-busy={actionPending}
            onClick={() => void submitVote(VOTE_DECISION.Approve)}
          >
            {actionPending ? "Отправляем…" : "Одобрить"}
          </button>
        </div>
      </dialog>

      <dialog
        ref={rejectDialogRef}
        className="modal"
        aria-labelledby="reject-title"
        onClose={() => setRejectOpen(false)}
      >
        <form
          onSubmit={(event) => {
            event.preventDefault();
            void submitVote(VOTE_DECISION.Reject);
          }}
        >
          <h2
            id="reject-title"
            className="flex items-start gap-2 text-[18px] font-semibold leading-[24px]"
          >
            <CircleX size={20} aria-hidden className="mt-[2px] shrink-0" />
            Отклонить предложение?
          </h2>
          <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
            Один голос «против» сразу закрывает предложение, версия страницы
            не меняется. Ваш голос окончательный.
          </p>

          {actionError && (
            <p className="field-error mt-4" role="alert">
              {actionError}
            </p>
          )}

          <div className="mt-4">
            <label className="label" htmlFor="reject-comment">
              Комментарий к отклонению
            </label>
            <textarea
              id="reject-comment"
              ref={rejectCommentRef}
              className="input"
              rows={3}
              value={comment}
              onChange={(event) => setComment(event.target.value)}
              placeholder="Почему эту правку нельзя принимать"
              aria-describedby="reject-comment-hint"
              disabled={actionPending}
            />
            <p id="reject-comment-hint" className="field-hint">
              Обязателен при отклонении: предложение сразу закроется.
            </p>
          </div>

          <div className="modal-actions">
            <button
              type="button"
              className="btn btn-ghost"
              disabled={actionPending}
              onClick={closeDialogs}
            >
              Отмена
            </button>
            <button
              type="submit"
              className="btn btn-danger-solid"
              disabled={actionPending || !comment.trim()}
              aria-busy={actionPending}
            >
              {actionPending ? "Отправляем…" : "Отклонить предложение"}
            </button>
          </div>
        </form>
      </dialog>

      <dialog
        ref={withdrawDialogRef}
        className="modal"
        aria-labelledby="withdraw-title"
        onClose={() => setWithdrawOpen(false)}
      >
        <h2
          id="withdraw-title"
          className="flex items-start gap-2 text-[18px] font-semibold leading-[24px]"
        >
          <Undo2 size={20} aria-hidden className="mt-[2px] shrink-0" />
          Отозвать предложение?
        </h2>
        <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
          Предложение закроется со статусом «Отозвано», голосование
          остановится, а страница документа не изменится. Действие нельзя
          отменить.
        </p>

        {actionError && (
          <p className="field-error mt-4" role="alert">
            {actionError}
          </p>
        )}

        <div className="modal-actions">
          <button
            ref={withdrawCancelRef}
            type="button"
            className="btn btn-ghost"
            disabled={actionPending}
            onClick={closeDialogs}
          >
            Не отзывать
          </button>
          <button
            type="button"
            className="btn btn-danger-solid"
            disabled={actionPending}
            aria-busy={actionPending}
            onClick={() => void submitWithdraw()}
          >
            {actionPending ? "Отзываем…" : "Отозвать"}
          </button>
        </div>
      </dialog>

      <dialog
        ref={removeDialogRef}
        className="modal"
        aria-labelledby="remove-voter-title"
        onClose={() => {
          setRemoveOpen(false);
          setRemoveTarget(null);
        }}
      >
        <h2
          id="remove-voter-title"
          className="flex items-start gap-2 text-[18px] font-semibold leading-[24px]"
        >
          <UserMinus size={20} aria-hidden className="mt-[2px] shrink-0" />
          Снять голосующего?
        </h2>
        <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
          {removeTarget ? (
            <>
              Пользователь{" "}
              <strong style={{ color: "var(--text)" }}>
                {removeTarget.user.username}
              </strong>{" "}
              будет снят из списка голосующих: его голос больше не ожидается и
              не учитывается в прогрессе. Если остальные уже одобрили,
              предложение будет принято и появится новая версия; если
              голосующих не останется — предложение закроется как истёкшее.
              Действие нельзя отменить.
            </>
          ) : (
            "Голосующий будет снят из списка."
          )}
        </p>

        {actionError && (
          <p className="field-error mt-4" role="alert">
            {actionError}
          </p>
        )}

        <div className="modal-actions">
          <button
            ref={removeCancelRef}
            type="button"
            className="btn btn-ghost"
            disabled={actionPending}
            onClick={closeDialogs}
          >
            Отмена
          </button>
          <button
            type="button"
            className="btn btn-danger-solid"
            disabled={actionPending || !removeTarget}
            aria-busy={actionPending}
            onClick={() => void submitRemoveVoter()}
          >
            {actionPending ? "Снимаем…" : "Снять голосующего"}
          </button>
        </div>
      </dialog>
    </div>
  );
}
