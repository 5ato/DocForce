"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import Link from "next/link";
import {
  ArrowLeft,
  CircleAlert,
  CircleCheck,
  Copy,
  Link2,
  Plus,
  ShieldAlert,
} from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import { NETWORK_ERROR_TEXT, type ProblemDetails } from "@/lib/auth-client";
import type {
  CommunityDetailDTO,
  InvitationListItemDTO,
  PagedResult,
  RoleListItemDTO,
  UserDTO,
} from "@/lib/api-types";
import { hasPermission, toCount } from "@/lib/api-types";
import { formatDate, isExpired, isExpiringSoon } from "@/lib/format-date";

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

async function readProblem(response: Response): Promise<ProblemDetails | null> {
  try {
    return (await response.json()) as ProblemDetails;
  } catch {
    return null;
  }
}

function actionErrorText(
  status: number,
  problem: ProblemDetails | null,
  forbiddenText: string,
): string {
  const code = `${problem?.title ?? ""} ${problem?.detail ?? ""}`;
  if (code.includes("Invitation.NotFound")) {
    return "Приглашение не найдено или уже отозвано";
  }
  if (code.includes("Role.NotFound")) {
    return "Выбранная роль не найдена в сообществе";
  }
  if (code.includes("Community.NotFound")) {
    return "Сообщество не найдено или у вас нет к нему доступа";
  }
  if (status === 502) return NETWORK_ERROR_TEXT;
  if (status === 403) return forbiddenText;
  if (status === 404) return "Приглашение не найдено или у вас нет к нему доступа";
  if (status === 409) return "Приглашение уже отозвано или недоступно";
  if (status === 400) {
    return "Проверьте параметры приглашения и попробуйте ещё раз";
  }
  if (problem?.detail && problem.detail.length <= 160) return problem.detail;
  return "Не удалось выполнить действие. Попробуйте ещё раз";
}

type LinkState = {
  invitationId: string;
  url: string;
};

export function InvitationsPage({ communityId }: { communityId: string }) {
  const revokeDialogRef = useRef<HTMLDialogElement>(null);
  const revokeCancelRef = useRef<HTMLButtonElement>(null);
  const linkInputRef = useRef<HTMLInputElement>(null);
  const copiedTimerRef = useRef<ReturnType<typeof setTimeout> | null>(null);

  const [me, setMe] = useState<UserDTO | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);
  const [communityName, setCommunityName] = useState<string | null>(null);

  const [accessState, setAccessState] = useState<
    "loading" | "ready" | "forbidden" | "notfound" | "error"
  >("loading");

  const [invitations, setInvitations] = useState<InvitationListItemDTO[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [listState, setListState] = useState<"loading" | "ready" | "error">(
    "loading",
  );
  const [loadingMore, setLoadingMore] = useState(false);
  const [moreError, setMoreError] = useState(false);

  const [roles, setRoles] = useState<RoleListItemDTO[]>([]);

  const [formRoleId, setFormRoleId] = useState("");
  const [formDays, setFormDays] = useState("7");
  const [formMaxUses, setFormMaxUses] = useState("");
  const [formError, setFormError] = useState<string | null>(null);
  const [maxUsesError, setMaxUsesError] = useState<string | null>(null);
  const [createPending, setCreatePending] = useState(false);

  const [inviteLink, setInviteLink] = useState<LinkState | null>(null);
  const [linkLoadingId, setLinkLoadingId] = useState<string | null>(null);
  const [linkError, setLinkError] = useState<string | null>(null);
  const [copied, setCopied] = useState(false);

  const [revokeTarget, setRevokeTarget] =
    useState<InvitationListItemDTO | null>(null);
  const [revokeOpen, setRevokeOpen] = useState(false);
  const [revokePending, setRevokePending] = useState(false);
  const [revokeError, setRevokeError] = useState<string | null>(null);

  const listPath = useCallback(
    (pageNumber: number) =>
      `/api/communities/${encodeURIComponent(communityId)}/invitations?page=${pageNumber}&pageSize=${PAGE_SIZE}`,
    [communityId],
  );

  const applyList = useCallback(
    (
      result: {
        status: number;
        data: PagedResult<InvitationListItemDTO> | null;
      },
      append: boolean,
    ) => {
      if (result.status === 401) {
        setSessionExpired(true);
        return;
      }
      if (result.status === 403 && !append) {
        setAccessState("forbidden");
        return;
      }
      if (!result.data) {
        if (append) {
          setLoadingMore(false);
          setMoreError(true);
        } else {
          setListState("error");
        }
        return;
      }
      const data = result.data;
      setInvitations((prev) =>
        append
          ? [
              ...prev,
              ...data.items.filter(
                (item) => !prev.some((old) => old.id === item.id),
              ),
            ]
          : data.items,
      );
      setPage(toCount(data.pageNumber) || 1);
      setTotalPages(toCount(data.totalPages) || 1);
      setLoadingMore(false);
      setMoreError(false);
      setListState("ready");
    },
    [],
  );

  const reloadList = useCallback(() => {
    setListState("loading");
    void fetchJson<PagedResult<InvitationListItemDTO>>(listPath(1)).then(
      (result) => applyList(result, false),
    );
  }, [listPath, applyList]);

  useEffect(() => {
    let cancelled = false;

    void fetchJson<UserDTO>("/api/users/me").then(({ status, data }) => {
      if (cancelled) return;
      if (status === 401) setSessionExpired(true);
      else if (data) setMe(data);
    });

    void (async () => {
      const detail = await fetchJson<CommunityDetailDTO>(
        `/api/communities/${encodeURIComponent(communityId)}`,
      );
      if (cancelled) return;
      if (detail.status === 401) {
        setSessionExpired(true);
        return;
      }
      if (detail.status === 404) {
        setAccessState("notfound");
        return;
      }
      if (!detail.data) {
        setAccessState("error");
        return;
      }
      setCommunityName(detail.data.name);
      if (
        !hasPermission(detail.data.myMembership?.permissions, "membermanage")
      ) {
        setAccessState("forbidden");
        return;
      }
      setAccessState("ready");

      const [listResult, rolesResult] = await Promise.all([
        fetchJson<PagedResult<InvitationListItemDTO>>(listPath(1)),
        fetchJson<PagedResult<RoleListItemDTO>>(
          `/api/communities/${encodeURIComponent(communityId)}/roles?page=1&pageSize=100`,
        ),
      ]);
      if (cancelled) return;
      applyList(listResult, false);
      if (rolesResult.status === 401) setSessionExpired(true);
      else if (rolesResult.data) {
        setRoles(rolesResult.data.items);
        if (rolesResult.data.items[0]) {
          setFormRoleId(rolesResult.data.items[0].id);
        }
      }
    })();

    return () => {
      cancelled = true;
    };
  }, [communityId, listPath, applyList]);

  useEffect(() => {
    const dialog = revokeDialogRef.current;
    if (dialog && revokeOpen && !dialog.open) {
      dialog.showModal();
      revokeCancelRef.current?.focus();
    }
  }, [revokeOpen]);

  useEffect(() => {
    return () => {
      if (copiedTimerRef.current) clearTimeout(copiedTimerRef.current);
    };
  }, []);

  function buildInviteUrl(token: string): string {
    return `${window.location.origin}/invite/${token}`;
  }

  function showToken(invitationId: string, token: string) {
    setLinkError(null);
    setCopied(false);
    setInviteLink({
      invitationId,
      url: buildInviteUrl(token),
    });
  }

  async function showInvitationLink(invitation: InvitationListItemDTO) {
    setLinkLoadingId(invitation.id);
    setLinkError(null);
    const result = await fetchJson<{ token?: string }>(
      `/api/invitations/${encodeURIComponent(invitation.id)}`,
    );
    setLinkLoadingId(null);
    if (result.status === 401) {
      setSessionExpired(true);
      return;
    }
    if (!result.data?.token) {
      setLinkError(
        "Не удалось получить ссылку приглашения. Возможно, оно уже недоступно.",
      );
      return;
    }
    showToken(invitation.id, result.data.token);
  }

  async function copyLink() {
    if (!inviteLink) return;
    try {
      await navigator.clipboard.writeText(inviteLink.url);
      setCopied(true);
      if (copiedTimerRef.current) clearTimeout(copiedTimerRef.current);
      copiedTimerRef.current = setTimeout(() => setCopied(false), 2000);
    } catch {
      linkInputRef.current?.select();
      setLinkError(
        "Не удалось скопировать автоматически — ссылка выделена, скопируйте вручную.",
      );
    }
  }

  function loadMore() {
    setLoadingMore(true);
    setMoreError(false);
    void fetchJson<PagedResult<InvitationListItemDTO>>(
      listPath(page + 1),
    ).then((result) => applyList(result, true));
  }

  async function onCreate(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFormError(null);
    setMaxUsesError(null);

    if (!formRoleId) {
      setFormError("Выберите роль для приглашения");
      document.getElementById("invite-role")?.focus();
      return;
    }

    let maxUses: number | null = null;
    if (formMaxUses.trim()) {
      const parsed = Number(formMaxUses);
      if (!Number.isInteger(parsed) || parsed < 1) {
        setMaxUsesError("Укажите целое число использований или оставьте пустым");
        document.getElementById("invite-max-uses")?.focus();
        return;
      }
      maxUses = parsed;
    }

    const expiresAt =
      formDays === "none"
        ? null
        : new Date(
            Date.now() + Number(formDays) * 86_400_000,
          ).toISOString();

    setCreatePending(true);
    let response: Response;
    try {
      response = await fetch(
        `/api/communities/${encodeURIComponent(communityId)}/invitations`,
        {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({
            roleId: formRoleId,
            expiresAt,
            maxUses,
          }),
        },
      );
    } catch {
      setCreatePending(false);
      setFormError(NETWORK_ERROR_TEXT);
      return;
    }

    if (response.status === 401) {
      setCreatePending(false);
      setSessionExpired(true);
      return;
    }

    if (!response.ok) {
      const problem = await readProblem(response);
      setCreatePending(false);
      setFormError(
        actionErrorText(
          response.status,
          problem,
          "Создавать приглашения могут только участники с правом управления сообществом",
        ),
      );
      return;
    }

    let token: string | null = null;
    try {
      const data: unknown = await response.json();
      if (
        typeof data === "object" &&
        data !== null &&
        typeof (data as { token?: unknown }).token === "string"
      ) {
        token = (data as { token: string }).token;
      }
    } catch {
      token = null;
    }

    setCreatePending(false);
    reloadList();

    if (token) {
      // Id нового приглашения в ответе нет — для выделения строки подтянем
      // список выше; ссылкой можно пользоваться сразу.
      const listResult = await fetchJson<
        PagedResult<InvitationListItemDTO>
      >(listPath(1));
      const newest = listResult.data?.items?.[0];
      showToken(newest?.id ?? "", token);
      return;
    }

    // Спека описывает NoContent без токена: находим newest и просим токен по id.
    const listResult = await fetchJson<PagedResult<InvitationListItemDTO>>(
      listPath(1),
    );
    const newest = listResult.data?.items?.[0];
    if (newest) {
      await showInvitationLink(newest);
    }
  }

  function closeRevokeDialog() {
    revokeDialogRef.current?.close();
    setRevokeOpen(false);
    setRevokeTarget(null);
    setRevokeError(null);
  }

  async function submitRevoke() {
    if (!revokeTarget) return;
    setRevokeError(null);
    setRevokePending(true);
    let response: Response;
    try {
      response = await fetch(
        `/api/communities/${encodeURIComponent(communityId)}/invitations/${encodeURIComponent(revokeTarget.id)}`,
        { method: "DELETE" },
      );
    } catch {
      setRevokePending(false);
      setRevokeError(NETWORK_ERROR_TEXT);
      return;
    }
    setRevokePending(false);

    if (response.ok) {
      if (inviteLink?.invitationId === revokeTarget.id) {
        setInviteLink(null);
      }
      closeRevokeDialog();
      reloadList();
      return;
    }
    if (response.status === 401) {
      closeRevokeDialog();
      setSessionExpired(true);
      return;
    }
    const problem = await readProblem(response);
    setRevokeError(
      actionErrorText(
        response.status,
        problem,
        "Отзывать приглашения могут только участники с правом управления сообществом",
      ),
    );
  }

  return (
    <div
      className="min-h-screen"
      style={{ background: "var(--bg)", color: "var(--text)" }}
    >
      <AppHeader username={me?.username ?? null} />

      <main className="mx-auto max-w-[1120px] px-4 pb-16 pt-12 md:px-8">
        <Link
          href={`/c/${communityId}`}
          className="inline-flex items-center gap-2 text-[13px] leading-[18px]"
          style={{ color: "var(--muted)" }}
        >
          <ArrowLeft size={16} aria-hidden />
          К сообществу
        </Link>

        {sessionExpired ? (
          <div className="mx-auto max-w-[480px] py-16 text-center">
            <h1 className="text-[24px] font-semibold leading-[30px]">
              Сессия истекла
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Войдите снова, чтобы открыть приглашения.
            </p>
            <Link href="/login" className="btn btn-primary mt-6">
              Войти
            </Link>
          </div>
        ) : accessState === "notfound" ? (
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
        ) : accessState === "loading" ? (
          <div aria-hidden className="mt-8 space-y-4">
            <span className="sr-only" role="status">
              Загружаем приглашения
            </span>
            <div className="skeleton w-56" style={{ height: "30px" }} />
            <div className="skeleton w-full" style={{ height: "160px" }} />
            <div className="skeleton w-full" style={{ height: "120px" }} />
          </div>
        ) : accessState === "error" ? (
          <p
            className="notice notice-error mt-8 flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
            role="alert"
          >
            <span className="flex items-start gap-2">
              <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
              Не удалось загрузить сообщество. Попробуйте ещё раз.
            </span>
            <button
              type="button"
              className="btn btn-secondary"
              onClick={() => window.location.reload()}
            >
              Повторить
            </button>
          </p>
        ) : accessState === "forbidden" ? (
          <div className="mx-auto max-w-[520px] py-16 text-center">
            <ShieldAlert
              size={32}
              aria-hidden
              className="mx-auto"
              style={{ color: "var(--muted)" }}
            />
            <h1 className="mt-4 text-[24px] font-semibold leading-[30px]">
              Нет доступа к приглашениям
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Управлять приглашениями могут только участники с правом
              управления сообществом.
            </p>
            <Link href={`/c/${communityId}`} className="btn btn-secondary mt-6">
              К сообществу
            </Link>
          </div>
        ) : (
          <>
            <h1 className="mt-4 text-[24px] font-semibold leading-[30px]">
              Приглашения
            </h1>
            <p className="muted mt-2">
              {communityName ?? "Сообщество"} · ссылки для вступления с ролью
            </p>

            <section
              className="card mt-8 max-w-[720px]"
              aria-labelledby="invite-create-title"
            >
              <h2
                id="invite-create-title"
                className="text-[18px] font-semibold leading-[24px]"
              >
                Новое приглашение
              </h2>
              <form onSubmit={onCreate} noValidate className="mt-4">
                {formError && (
                  <p className="field-error mb-4" role="alert">
                    {formError}
                  </p>
                )}

                <div className="grid gap-4 sm:grid-cols-3">
                  <div>
                    <label className="label" htmlFor="invite-role">
                      Роль
                    </label>
                    <select
                      id="invite-role"
                      className="input"
                      value={formRoleId}
                      onChange={(event) => setFormRoleId(event.target.value)}
                      disabled={createPending || roles.length === 0}
                    >
                      {roles.length === 0 && (
                        <option value="">Загружаем роли…</option>
                      )}
                      {roles.map((role) => (
                        <option key={role.id} value={role.id}>
                          {role.name}
                        </option>
                      ))}
                    </select>
                  </div>

                  <div>
                    <label className="label" htmlFor="invite-days">
                      Срок действия
                    </label>
                    <select
                      id="invite-days"
                      className="input"
                      value={formDays}
                      onChange={(event) => setFormDays(event.target.value)}
                      disabled={createPending}
                    >
                      <option value="1">1 день</option>
                      <option value="7">7 дней</option>
                      <option value="30">30 дней</option>
                      <option value="none">Без срока</option>
                    </select>
                  </div>

                  <div>
                    <label className="label" htmlFor="invite-max-uses">
                      Лимит использований
                    </label>
                    <input
                      id="invite-max-uses"
                      className="input"
                      type="number"
                      min={1}
                      step={1}
                      inputMode="numeric"
                      placeholder="Без лимита"
                      value={formMaxUses}
                      onChange={(event) => {
                        setFormMaxUses(event.target.value);
                        if (maxUsesError) setMaxUsesError(null);
                      }}
                      disabled={createPending}
                      aria-invalid={maxUsesError ? true : undefined}
                      aria-describedby={
                        maxUsesError ? "invite-max-uses-error" : undefined
                      }
                    />
                    {maxUsesError && (
                      <p id="invite-max-uses-error" className="field-error">
                        {maxUsesError}
                      </p>
                    )}
                  </div>
                </div>

                <div className="mt-5 flex flex-wrap items-center gap-3">
                  <button
                    type="submit"
                    className="btn btn-primary"
                    disabled={createPending || roles.length === 0}
                    aria-busy={createPending}
                  >
                    <Plus size={16} aria-hidden />
                    {createPending ? "Создаём…" : "Создать приглашение"}
                  </button>
                  <span className="muted">
                    Ссылка появится сразу после создания.
                  </span>
                </div>
              </form>
            </section>

            {(inviteLink || linkError) && (
              <section
                className="card mt-6 max-w-[720px]"
                aria-labelledby="invite-link-title"
              >
                <h2
                  id="invite-link-title"
                  className="flex items-center gap-2 text-[15px] font-semibold leading-[22px]"
                >
                  <Link2 size={16} aria-hidden />
                  Ссылка-приглашение
                </h2>
                {inviteLink && (
                  <div className="mt-3 flex flex-wrap items-center gap-2">
                    <input
                      ref={linkInputRef}
                      className="input mono min-w-0 flex-1"
                      style={{ width: "auto" }}
                      readOnly
                      value={inviteLink.url}
                      aria-label="Ссылка приглашения"
                      onFocus={(event) => event.currentTarget.select()}
                    />
                    <button
                      type="button"
                      className="btn btn-secondary shrink-0"
                      onClick={() => void copyLink()}
                    >
                      {copied ? (
                        <>
                          <CircleCheck size={16} aria-hidden />
                          Скопировано
                        </>
                      ) : (
                        <>
                          <Copy size={16} aria-hidden />
                          Скопировать
                        </>
                      )}
                    </button>
                  </div>
                )}
                {linkError && (
                  <p className="field-error mt-2" role="alert">
                    {linkError}
                  </p>
                )}
                {inviteLink && (
                  <p className="muted mt-2" role="status">
                    Отправьте эту ссылку тем, кого хотите пригласить.
                  </p>
                )}
              </section>
            )}

            <section className="mt-10" aria-labelledby="invite-list-title">
              <h2
                id="invite-list-title"
                className="text-[18px] font-semibold leading-[24px]"
              >
                Существующие приглашения
              </h2>
              <p className="muted mt-1">
                Нажмите на приглашение, чтобы снова показать его ссылку.
              </p>

              {listState === "loading" && (
                <div aria-hidden className="mt-4 space-y-3">
                  <span className="sr-only" role="status">
                    Загружаем приглашения
                  </span>
                  <div className="skeleton w-full" style={{ height: "96px" }} />
                </div>
              )}

              {listState === "error" && (
                <p
                  className="notice notice-error mt-4 flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
                  role="alert"
                >
                  <span className="flex items-start gap-2">
                    <CircleAlert
                      size={16}
                      aria-hidden
                      className="mt-[1px] shrink-0"
                    />
                    Не удалось загрузить приглашения. Попробуйте ещё раз.
                  </span>
                  <button
                    type="button"
                    className="btn btn-secondary"
                    onClick={reloadList}
                  >
                    Повторить
                  </button>
                </p>
              )}

              {listState === "ready" && invitations.length === 0 && (
                <p className="py-8 text-center" style={{ color: "var(--muted)" }}>
                  Приглашений пока нет. Создайте первое выше.
                </p>
              )}

              {invitations.length > 0 && (
                <div className="mt-4 overflow-x-auto">
                  <table className="table min-w-[640px]">
                    <thead>
                      <tr>
                        <th scope="col">Роль</th>
                        <th scope="col">Создано</th>
                        <th scope="col">Срок</th>
                        <th scope="col">Использовано</th>
                        <th scope="col">
                          <span className="sr-only">Действия</span>
                        </th>
                      </tr>
                    </thead>
                    <tbody>
                      {invitations.map((invitation) => {
                        const expired = invitation.expiresAt
                          ? isExpired(invitation.expiresAt)
                          : false;
                        const soon =
                          invitation.expiresAt &&
                          !expired &&
                          isExpiringSoon(invitation.expiresAt);
                        const exhausted =
                          invitation.maxUses !== null &&
                          toCount(invitation.usedCount) >=
                            toCount(invitation.maxUses);
                        const isLinkLoading =
                          linkLoadingId === invitation.id;
                        const isSelected =
                          inviteLink?.invitationId === invitation.id;
                        return (
                          <tr
                            key={invitation.id}
                            onClick={() => void showInvitationLink(invitation)}
                            style={{
                              cursor: "pointer",
                              background: isSelected
                                ? "var(--sunken)"
                                : undefined,
                            }}
                            aria-label={`Приглашение с ролью ${invitation.role.name}: показать ссылку`}
                          >
                            <td>
                              <span className="flex flex-wrap items-center gap-2">
                                <span className="font-medium">
                                  {invitation.role.name}
                                </span>
                                {expired && (
                                  <span className="badge status-expired">
                                    Истекло
                                  </span>
                                )}
                                {!expired && exhausted && (
                                  <span className="badge status-withdrawn">
                                    Исчерпано
                                  </span>
                                )}
                                {isLinkLoading && (
                                  <span className="muted">загружаем ссылку…</span>
                                )}
                              </span>
                            </td>
                            <td>
                              <time
                                dateTime={invitation.createdAt}
                                style={{ color: "var(--muted)" }}
                              >
                                {formatDate(invitation.createdAt)}
                              </time>
                              <span className="muted block">
                                {invitation.createdBy.username}
                              </span>
                            </td>
                            <td>
                              {invitation.expiresAt ? (
                                <time
                                  dateTime={invitation.expiresAt}
                                  style={
                                    expired || soon
                                      ? {
                                          color: "var(--warning)",
                                          fontWeight: 600,
                                        }
                                      : { color: "var(--muted)" }
                                  }
                                >
                                  до {formatDate(invitation.expiresAt)}
                                </time>
                              ) : (
                                <span style={{ color: "var(--muted)" }}>
                                  без срока
                                </span>
                              )}
                            </td>
                            <td style={{ color: "var(--muted)" }}>
                              {invitation.maxUses === null
                                ? `${toCount(invitation.usedCount)} · без лимита`
                                : `${toCount(invitation.usedCount)} из ${toCount(invitation.maxUses)}`}
                            </td>
                            <td>
                              <button
                                type="button"
                                className="btn btn-danger"
                                onClick={(event) => {
                                  event.stopPropagation();
                                  setRevokeError(null);
                                  setRevokeTarget(invitation);
                                  setRevokeOpen(true);
                                }}
                              >
                                Отозвать
                              </button>
                            </td>
                          </tr>
                        );
                      })}
                    </tbody>
                  </table>
                </div>
              )}

              {moreError && (
                <p className="field-error mt-2" role="alert">
                  Не удалось подгрузить ещё.{" "}
                  <button
                    type="button"
                    className="btn btn-ghost"
                    style={{ minHeight: "auto", padding: "0 4px" }}
                    onClick={loadMore}
                  >
                    Повторить
                  </button>
                </p>
              )}

              {listState === "ready" &&
                page < totalPages &&
                !moreError && (
                  <button
                    type="button"
                    className="btn btn-secondary mt-4"
                    disabled={loadingMore}
                    aria-busy={loadingMore}
                    onClick={loadMore}
                  >
                    {loadingMore ? "Загружаем…" : "Показать ещё"}
                  </button>
                )}
            </section>
          </>
        )}
      </main>

      <dialog
        ref={revokeDialogRef}
        className="modal"
        aria-labelledby="revoke-title"
        onClose={() => {
          setRevokeOpen(false);
          setRevokeTarget(null);
        }}
      >
        <h2
          id="revoke-title"
          className="text-[18px] font-semibold leading-[24px]"
        >
          Отозвать приглашение?
        </h2>
        <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
          {revokeTarget ? (
            <>
              Ссылка с ролью{" "}
              <strong style={{ color: "var(--text)" }}>
                {revokeTarget.role.name}
              </strong>{" "}
              перестанет работать: новые участники по ней вступить не смогут.
              Уже вступившие участники не затрагиваются. Действие нельзя
              отменить.
            </>
          ) : (
            "Ссылка перестанет работать."
          )}
        </p>

        {revokeError && (
          <p className="field-error mt-4" role="alert">
            {revokeError}
          </p>
        )}

        <div className="modal-actions">
          <button
            ref={revokeCancelRef}
            type="button"
            className="btn btn-ghost"
            disabled={revokePending}
            onClick={closeRevokeDialog}
          >
            Не отзывать
          </button>
          <button
            type="button"
            className="btn btn-danger-solid"
            disabled={revokePending || !revokeTarget}
            aria-busy={revokePending}
            onClick={() => void submitRevoke()}
          >
            {revokePending ? "Отзываем…" : "Отозвать"}
          </button>
        </div>
      </dialog>
    </div>
  );
}
