"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import Link from "next/link";
import { useQueryClient } from "@tanstack/react-query";
import {
  ArrowLeft,
  CircleAlert,
  CircleCheck,
  Crown,
  UserMinus,
} from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import { NETWORK_ERROR_TEXT, type ProblemDetails } from "@/lib/auth-client";
import type {
  CommunityDetailDTO,
  MemberListItemDTO,
  PagedResult,
  RoleListItemDTO,
  UserDTO,
} from "@/lib/api-types";
import { hasPermission, toCount } from "@/lib/api-types";
import { formatDate } from "@/lib/format-date";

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
  // Backend: Community.Owner.ChangeRole (смена роли) и Member.Owner.Exclude (исключение).
  if (code.includes("Member.Owner") || code.includes("Owner.ChangeRole")) {
    return "Владельца сообщества изменить или исключить нельзя";
  }
  if (code.includes("Member.NotFound")) {
    return "Участник уже не состоит в сообществе";
  }
  if (code.includes("Role.NotFound")) {
    return "Выбранная роль не найдена в сообществе";
  }
  if (status === 502) return NETWORK_ERROR_TEXT;
  if (status === 403) return forbiddenText;
  if (status === 404) return "Участник не найден или у вас нет к нему доступа";
  if (status === 409) return "Действие сейчас недоступно для этого участника";
  if (problem?.detail && problem.detail.length <= 160) return problem.detail;
  return "Не удалось выполнить действие. Попробуйте ещё раз";
}

type RoleChangeTarget = {
  member: MemberListItemDTO;
  role: RoleListItemDTO;
};

export function MembersPage({ communityId }: { communityId: string }) {
  const queryClient = useQueryClient();
  const roleDialogRef = useRef<HTMLDialogElement>(null);
  const roleCancelRef = useRef<HTMLButtonElement>(null);
  const excludeDialogRef = useRef<HTMLDialogElement>(null);
  const excludeCancelRef = useRef<HTMLButtonElement>(null);

  const [me, setMe] = useState<UserDTO | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);
  const [communityName, setCommunityName] = useState<string | null>(null);
  const [canManage, setCanManage] = useState(false);

  const [members, setMembers] = useState<MemberListItemDTO[]>([]);
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [loadState, setLoadState] = useState<
    "loading" | "ready" | "notfound" | "error"
  >("loading");
  const [loadingMore, setLoadingMore] = useState(false);
  const [moreError, setMoreError] = useState(false);

  const [roles, setRoles] = useState<RoleListItemDTO[]>([]);
  const rolesById = new Map(roles.map((role) => [role.id, role]));

  const [roleChange, setRoleChange] = useState<RoleChangeTarget | null>(null);
  const [roleOpen, setRoleOpen] = useState(false);
  const [excludeTarget, setExcludeTarget] =
    useState<MemberListItemDTO | null>(null);
  const [excludeOpen, setExcludeOpen] = useState(false);
  const [actionPending, setActionPending] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);

  const membersPath = useCallback(
    (pageNumber: number) =>
      `/api/communities/${encodeURIComponent(communityId)}/members?page=${pageNumber}&pageSize=${PAGE_SIZE}`,
    [communityId],
  );

  const applyMembersPage = useCallback(
    (
      result: { status: number; data: PagedResult<MemberListItemDTO> | null },
      append: boolean,
    ) => {
      if (result.status === 401) {
        setSessionExpired(true);
        return;
      }
      if (!result.data) {
        if (append) {
          setLoadingMore(false);
          setMoreError(true);
        } else {
          setLoadState("error");
        }
        return;
      }
      const data = result.data;
      setMembers((prev) =>
        append
          ? [
              ...prev,
              ...data.items.filter(
                (item) =>
                  !prev.some((old) => old.memberId === item.memberId),
              ),
            ]
          : data.items,
      );
      setPage(toCount(data.pageNumber) || 1);
      setTotalPages(toCount(data.totalPages) || 1);
      setLoadingMore(false);
      setMoreError(false);
      setLoadState("ready");
    },
    [],
  );

  const reloadMembers = useCallback(() => {
    void fetchJson<PagedResult<MemberListItemDTO>>(membersPath(1)).then(
      (result) => applyMembersPage(result, false),
    );
  }, [membersPath, applyMembersPage]);

  useEffect(() => {
    let cancelled = false;

    void fetchJson<CommunityDetailDTO>(
      `/api/communities/${encodeURIComponent(communityId)}`,
    ).then(({ status, data }) => {
      if (cancelled) return;
      if (status === 401) setSessionExpired(true);
      else if (status === 404) setLoadState("notfound");
      else if (data) {
        setCommunityName(data.name);
        setCanManage(
          hasPermission(data.myMembership?.permissions, "membermanage"),
        );
      }
    });

    void fetchJson<UserDTO>("/api/users/me").then(({ status, data }) => {
      if (cancelled) return;
      if (status === 401) setSessionExpired(true);
      else if (data) setMe(data);
    });

    void fetchJson<PagedResult<MemberListItemDTO>>(membersPath(1)).then(
      (result) => {
        if (!cancelled) applyMembersPage(result, false);
      },
    );

    void fetchJson<PagedResult<RoleListItemDTO>>(
      `/api/communities/${encodeURIComponent(communityId)}/roles?page=1&pageSize=100`,
    ).then(({ status, data }) => {
      if (cancelled) return;
      if (status === 401) setSessionExpired(true);
      else if (data) setRoles(data.items);
    });

    return () => {
      cancelled = true;
    };
  }, [communityId, membersPath, applyMembersPage]);

  useEffect(() => {
    const dialog = roleDialogRef.current;
    if (dialog && roleOpen && !dialog.open) {
      dialog.showModal();
      roleCancelRef.current?.focus();
    }
  }, [roleOpen]);

  useEffect(() => {
    const dialog = excludeDialogRef.current;
    if (dialog && excludeOpen && !dialog.open) {
      dialog.showModal();
      excludeCancelRef.current?.focus();
    }
  }, [excludeOpen]);

  function loadMore() {
    setLoadingMore(true);
    setMoreError(false);
    void fetchJson<PagedResult<MemberListItemDTO>>(
      membersPath(page + 1),
    ).then((result) => applyMembersPage(result, true));
  }

  function closeDialogs() {
    roleDialogRef.current?.close();
    excludeDialogRef.current?.close();
    setRoleOpen(false);
    setExcludeOpen(false);
    setRoleChange(null);
    setExcludeTarget(null);
    setActionError(null);
  }

  async function handleActionResponse(
    response: Response,
    forbiddenText: string,
  ): Promise<boolean> {
    if (response.ok) {
      closeDialogs();
      reloadMembers();
      // Смена роли/исключение меняют состав голосующих: обновляем
      // бейдж и список входящих (ключи ['me', 'pending-votes', ...]).
      void queryClient.invalidateQueries({
        queryKey: ["me", "pending-votes"],
      });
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

  async function submitRoleChange() {
    if (!roleChange) return;
    setActionError(null);
    setActionPending(true);
    let response: Response;
    try {
      response = await fetch(
        `/api/communities/${encodeURIComponent(communityId)}/members/${encodeURIComponent(roleChange.member.memberId)}`,
        {
          method: "PATCH",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ roleId: roleChange.role.id }),
        },
      );
    } catch {
      setActionPending(false);
      setActionError(NETWORK_ERROR_TEXT);
      return;
    }
    setActionPending(false);
    await handleActionResponse(
      response,
      "Изменять роли могут только участники с правом управления сообществом",
    );
  }

  async function submitExclude() {
    if (!excludeTarget) return;
    setActionError(null);
    setActionPending(true);
    let response: Response;
    try {
      response = await fetch(
        `/api/communities/${encodeURIComponent(communityId)}/members/${encodeURIComponent(excludeTarget.memberId)}`,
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
      "Исключать участников могут только участники с правом управления сообществом",
    );
  }

  function roleVotes(role: RoleListItemDTO | undefined): boolean {
    return hasPermission(role?.permissions, "proposalvote");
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
              Войдите снова, чтобы открыть участников.
            </p>
            <Link href="/login" className="btn btn-primary mt-6">
              Войти
            </Link>
          </div>
        ) : loadState === "notfound" ? (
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
            <h1 className="mt-4 text-[24px] font-semibold leading-[30px]">
              Участники
            </h1>
            <p className="muted mt-2">
              {communityName ?? "Сообщество"}
              {canManage
                ? " · вы можете менять роли и исключать участников"
                : " · роли и исключение доступны управляющим участникам"}
            </p>

            {loadState === "loading" && (
              <div aria-hidden className="mt-8 space-y-3">
                <span className="sr-only" role="status">
                  Загружаем участников
                </span>
                <div className="skeleton w-full" style={{ height: "120px" }} />
                <div className="skeleton w-full" style={{ height: "120px" }} />
              </div>
            )}

            {loadState === "error" && (
              <p
                className="notice notice-error mt-8 flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
                role="alert"
              >
                <span className="flex items-start gap-2">
                  <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
                  Не удалось загрузить участников. Попробуйте ещё раз.
                </span>
                <button
                  type="button"
                  className="btn btn-secondary"
                  onClick={() => {
                    setLoadState("loading");
                    reloadMembers();
                  }}
                >
                  Повторить
                </button>
              </p>
            )}

            {loadState === "ready" && members.length === 0 && (
              <p className="py-8 text-center" style={{ color: "var(--muted)" }}>
                В сообществе пока нет участников.
              </p>
            )}

            {members.length > 0 && (
              <div className="mt-8 overflow-x-auto">
                <table className="table min-w-[640px]">
                  <thead>
                    <tr>
                      <th scope="col">Участник</th>
                      <th scope="col">Роль</th>
                      <th scope="col">Вступил</th>
                      {canManage && <th scope="col">Действия</th>}
                    </tr>
                  </thead>
                  <tbody>
                    {members.map((member) => {
                      const isSelf = !!me && member.user.id === me.id;
                      const currentRole =
                        rolesById.get(member.role.id) ?? member.role;
                      const votes = roleVotes(
                        rolesById.get(member.role.id),
                      );
                      const showControls = canManage && !member.isOwner;
                      return (
                        <tr key={member.memberId}>
                          <td>
                            <span className="flex min-w-0 items-center gap-3">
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
                              <span className="min-w-0">
                                <span
                                  className="block truncate font-medium"
                                  title={member.user.username}
                                >
                                  {member.user.username}
                                </span>
                                {isSelf && (
                                  <span className="badge role-contributor mt-1">
                                    Вы
                                  </span>
                                )}
                              </span>
                            </span>
                          </td>
                          <td>
                            {showControls ? (
                              <label className="flex flex-wrap items-center gap-2">
                                <span className="sr-only">
                                  Роль участника {member.user.username}
                                </span>
                                <select
                                  key={`${member.memberId}-${member.role.id}`}
                                  className="input"
                                  style={{ width: "auto", minWidth: "168px" }}
                                  defaultValue={member.role.id}
                                  disabled={actionPending}
                                  onChange={(event) => {
                                    const nextRole = rolesById.get(
                                      event.target.value,
                                    );
                                    if (!nextRole || nextRole.id === member.role.id) {
                                      return;
                                    }
                                    setActionError(null);
                                    setRoleChange({ member, role: nextRole });
                                    setRoleOpen(true);
                                  }}
                                >
                                  {roles.map((role) => (
                                    <option key={role.id} value={role.id}>
                                      {role.name}
                                    </option>
                                  ))}
                                </select>
                                {votes && (
                                  <span
                                    className="inline-flex items-center gap-1 text-[13px] leading-[18px]"
                                    style={{ color: "var(--muted)" }}
                                  >
                                    <CircleCheck
                                      size={14}
                                      aria-hidden
                                      style={{ color: "var(--success)" }}
                                    />
                                    Голосует
                                  </span>
                                )}
                              </label>
                            ) : (
                              <span className="flex flex-wrap items-center gap-2">
                                <span>{currentRole.name}</span>
                                {member.isOwner && (
                                  <span className="badge role-maintainer">
                                    <Crown size={14} aria-hidden />
                                    Владелец
                                  </span>
                                )}
                                {votes && (
                                  <span
                                    className="inline-flex items-center gap-1 text-[13px] leading-[18px]"
                                    style={{ color: "var(--muted)" }}
                                  >
                                    <CircleCheck
                                      size={14}
                                      aria-hidden
                                      style={{ color: "var(--success)" }}
                                    />
                                    Голосует
                                  </span>
                                )}
                              </span>
                            )}
                          </td>
                          <td>
                            <time
                              dateTime={member.joinedAt}
                              style={{ color: "var(--muted)" }}
                            >
                              {formatDate(member.joinedAt)}
                            </time>
                          </td>
                          {canManage && (
                            <td>
                              {!member.isOwner && (
                                <button
                                  type="button"
                                  className="btn btn-danger"
                                  onClick={() => {
                                    setActionError(null);
                                    setExcludeTarget(member);
                                    setExcludeOpen(true);
                                  }}
                                >
                                  <UserMinus size={16} aria-hidden />
                                  Исключить
                                </button>
                              )}
                            </td>
                          )}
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

            {loadState === "ready" && page < totalPages && !moreError && (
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
          </>
        )}
      </main>

      <dialog
        ref={roleDialogRef}
        className="modal"
        aria-labelledby="role-change-title"
        onClose={() => {
          setRoleOpen(false);
          setRoleChange(null);
        }}
      >
        <h2
          id="role-change-title"
          className="text-[18px] font-semibold leading-[24px]"
        >
          Сменить роль?
        </h2>
        <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
          {roleChange ? (
            <>
              Участник{" "}
              <strong style={{ color: "var(--text)" }}>
                {roleChange.member.user.username}
              </strong>{" "}
              получит роль{" "}
              <strong style={{ color: "var(--text)" }}>
                {roleChange.role.name}
              </strong>
              . Изменится состав голосующих в новых предложениях — уже
              открытые предложения затронуты не будут.
            </>
          ) : (
            "Изменится состав голосующих в новых предложениях."
          )}
        </p>

        {actionError && (
          <p className="field-error mt-4" role="alert">
            {actionError}
          </p>
        )}

        <div className="modal-actions">
          <button
            ref={roleCancelRef}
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
            disabled={actionPending || !roleChange}
            aria-busy={actionPending}
            onClick={() => void submitRoleChange()}
          >
            {actionPending ? "Сохраняем…" : "Сменить роль"}
          </button>
        </div>
      </dialog>

      <dialog
        ref={excludeDialogRef}
        className="modal"
        aria-labelledby="exclude-title"
        onClose={() => {
          setExcludeOpen(false);
          setExcludeTarget(null);
        }}
      >
        <h2
          id="exclude-title"
          className="text-[18px] font-semibold leading-[24px]"
        >
          Исключить участника?
        </h2>
        <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
          {excludeTarget ? (
            <>
              Пользователь{" "}
              <strong style={{ color: "var(--text)" }}>
                {excludeTarget.user.username}
              </strong>{" "}
              потеряет доступ к сообществу. Его ожидающие голоса в открытых
              предложениях будут сняты — это может изменить исход
              голосований, вплоть до принятия предложения. Действие нельзя
              отменить.
            </>
          ) : (
            "Участник потеряет доступ к сообществу."
          )}
        </p>

        {actionError && (
          <p className="field-error mt-4" role="alert">
            {actionError}
          </p>
        )}

        <div className="modal-actions">
          <button
            ref={excludeCancelRef}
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
            disabled={actionPending || !excludeTarget}
            aria-busy={actionPending}
            onClick={() => void submitExclude()}
          >
            {actionPending ? "Исключаем…" : "Исключить"}
          </button>
        </div>
      </dialog>
    </div>
  );
}
