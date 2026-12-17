"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQueryClient } from "@tanstack/react-query";
import {
  ArrowLeft,
  CircleAlert,
  CircleCheck,
  KeyRound,
  LogOut,
  Trash2,
} from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import { NETWORK_ERROR_TEXT, type ProblemDetails } from "@/lib/auth-client";
import type {
  CommunityDetailDTO,
  PagedResult,
  PermissionListItemDTO,
  UserDTO,
} from "@/lib/api-types";
import { hasPermission } from "@/lib/api-types";

const NAME_MIN = 4;
const NAME_MAX = 32;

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

function nameErrorText(problem: ProblemDetails | null, status: number): string {
  const code = `${problem?.title ?? ""} ${problem?.detail ?? ""}`;
  if (code.includes("Name.TooLong") || code.includes("TooLong")) {
    return `Название должно быть не длиннее ${NAME_MAX} символов`;
  }
  if (code.includes("Name.ToShort") || code.includes("TooShort")) {
    return `Название должно быть не короче ${NAME_MIN} символов`;
  }
  if (code.includes("Name.Required")) return "Укажите название сообщества";
  if (problem?.errors) {
    for (const [key, messages] of Object.entries(problem.errors)) {
      if (key.toLowerCase() === "name" && messages?.[0]) return messages[0];
    }
  }
  if (status === 403) {
    return "Переименовывать могут только участники с правом управления сообществом";
  }
  if (status === 404) return "Сообщество не найдено или у вас нет к нему доступа";
  if (problem?.detail && problem.detail.length <= 160) return problem.detail;
  return "Не удалось сохранить название. Попробуйте ещё раз";
}

export function CommunitySettingsPage({
  communityId,
}: {
  communityId: string;
}) {
  const router = useRouter();
  const queryClient = useQueryClient();

  const leaveDialogRef = useRef<HTMLDialogElement>(null);
  const leaveCancelRef = useRef<HTMLButtonElement>(null);
  const deleteDialogRef = useRef<HTMLDialogElement>(null);
  const deleteCancelRef = useRef<HTMLButtonElement>(null);
  const deleteInputRef = useRef<HTMLInputElement>(null);

  const [me, setMe] = useState<UserDTO | null>(null);
  const [sessionExpired, setSessionExpired] = useState(false);
  const [loadState, setLoadState] = useState<
    "loading" | "ready" | "notfound" | "error"
  >("loading");

  const [communityName, setCommunityName] = useState("");
  const [isOwner, setIsOwner] = useState(false);
  const [canManage, setCanManage] = useState(false);

  const [nameValue, setNameValue] = useState("");
  const [nameError, setNameError] = useState<string | null>(null);
  const [namePending, setNamePending] = useState(false);
  const [nameSaved, setNameSaved] = useState(false);

  const [permissions, setPermissions] = useState<PermissionListItemDTO[]>([]);
  const [permissionsFailed, setPermissionsFailed] = useState(false);

  const [leaveOpen, setLeaveOpen] = useState(false);
  const [leavePending, setLeavePending] = useState(false);
  const [leaveError, setLeaveError] = useState<string | null>(null);

  const [deleteOpen, setDeleteOpen] = useState(false);
  const [deleteConfirm, setDeleteConfirm] = useState("");
  const [deletePending, setDeletePending] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);

  const applyDetail = useCallback(
    (result: { status: number; data: CommunityDetailDTO | null }) => {
      if (result.status === 401) {
        setSessionExpired(true);
        return;
      }
      if (result.status === 404 || result.status === 403) {
        setLoadState("notfound");
        return;
      }
      if (!result.data) {
        setLoadState("error");
        return;
      }
      setCommunityName(result.data.name);
      setNameValue(result.data.name);
      setIsOwner(result.data.myMembership.isOwner);
      setCanManage(
        hasPermission(result.data.myMembership.permissions, "groupmanage"),
      );
      setLoadState("ready");
    },
    [],
  );

  useEffect(() => {
    let cancelled = false;

    void fetchJson<CommunityDetailDTO>(
      `/api/communities/${encodeURIComponent(communityId)}`,
    ).then((result) => {
      if (!cancelled) applyDetail(result);
    });

    void fetchJson<UserDTO>("/api/users/me").then(({ status, data }) => {
      if (cancelled) return;
      if (status === 401) setSessionExpired(true);
      else if (data) setMe(data);
    });

    void fetchJson<PagedResult<PermissionListItemDTO>>(
      "/api/permissions?page=1&pageSize=100",
    ).then(({ status, data }) => {
      if (cancelled) return;
      if (status === 401) setSessionExpired(true);
      else if (data) setPermissions(data.items);
      else setPermissionsFailed(true);
    });

    return () => {
      cancelled = true;
    };
  }, [communityId, applyDetail]);

  useEffect(() => {
    const dialog = leaveDialogRef.current;
    if (dialog && leaveOpen && !dialog.open) {
      dialog.showModal();
      leaveCancelRef.current?.focus();
    }
  }, [leaveOpen]);

  useEffect(() => {
    const dialog = deleteDialogRef.current;
    if (dialog && deleteOpen && !dialog.open) {
      dialog.showModal();
      deleteInputRef.current?.focus();
    }
  }, [deleteOpen]);

  function validateName(value: string): string | null {
    const trimmed = value.trim();
    if (!trimmed) return "Укажите название сообщества";
    if (trimmed.length < NAME_MIN) {
      return `Название должно быть не короче ${NAME_MIN} символов`;
    }
    if (trimmed.length > NAME_MAX) {
      return `Название должно быть не длиннее ${NAME_MAX} символов`;
    }
    return null;
  }

  async function onRename(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const clientError = validateName(nameValue);
    if (clientError) {
      setNameError(clientError);
      document.getElementById("community-name")?.focus();
      return;
    }

    setNameError(null);
    setNameSaved(false);
    setNamePending(true);

    let response: Response;
    try {
      response = await fetch(
        `/api/communities/${encodeURIComponent(communityId)}`,
        {
          method: "PATCH",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ name: nameValue.trim() }),
        },
      );
    } catch {
      setNamePending(false);
      setNameError(NETWORK_ERROR_TEXT);
      return;
    }

    setNamePending(false);

    if (response.ok) {
      setCommunityName(nameValue.trim());
      setNameValue(nameValue.trim());
      setNameSaved(true);
      setDeleteConfirm("");
      return;
    }
    if (response.status === 401) {
      setSessionExpired(true);
      return;
    }
    const problem = await readProblem(response);
    setNameError(nameErrorText(problem, response.status));
    document.getElementById("community-name")?.focus();
  }

  function closeLeaveDialog() {
    leaveDialogRef.current?.close();
    setLeaveOpen(false);
    setLeaveError(null);
  }

  async function submitLeave() {
    setLeaveError(null);
    setLeavePending(true);
    let response: Response;
    try {
      response = await fetch(
        `/api/communities/${encodeURIComponent(communityId)}/members/me`,
        { method: "DELETE" },
      );
    } catch {
      setLeavePending(false);
      setLeaveError(NETWORK_ERROR_TEXT);
      return;
    }
    setLeavePending(false);

    if (response.ok) {
      closeLeaveDialog();
      void queryClient.invalidateQueries({
        queryKey: ["me", "pending-votes"],
      });
      router.push("/home");
      router.refresh();
      return;
    }
    if (response.status === 401) {
      closeLeaveDialog();
      setSessionExpired(true);
      return;
    }
    const problem = await readProblem(response);
    const code = `${problem?.title ?? ""} ${problem?.detail ?? ""}`;
    if (code.includes("Owner.Leave")) {
      setLeaveError("Владелец не может покинуть сообщество");
    } else if (response.status === 403) {
      setLeaveError("У вас нет прав на это действие");
    } else if (response.status === 404) {
      setLeaveError("Сообщество не найдено или вы уже не его участник");
    } else {
      setLeaveError(
        problem?.detail && problem.detail.length <= 160
          ? problem.detail
          : "Не удалось покинуть сообщество. Попробуйте ещё раз",
      );
    }
  }

  function closeDeleteDialog() {
    deleteDialogRef.current?.close();
    setDeleteOpen(false);
    setDeleteConfirm("");
    setDeleteError(null);
  }

  async function submitDelete() {
    setDeleteError(null);
    setDeletePending(true);
    let response: Response;
    try {
      response = await fetch(
        `/api/communities/${encodeURIComponent(communityId)}`,
        { method: "DELETE" },
      );
    } catch {
      setDeletePending(false);
      setDeleteError(NETWORK_ERROR_TEXT);
      return;
    }
    setDeletePending(false);

    if (response.ok) {
      closeDeleteDialog();
      router.push("/home");
      router.refresh();
      return;
    }
    if (response.status === 401) {
      closeDeleteDialog();
      setSessionExpired(true);
      return;
    }
    const problem = await readProblem(response);
    const code = `${problem?.title ?? ""} ${problem?.detail ?? ""}`;
    if (code.includes("Documents.Conflict") || response.status === 409) {
      setDeleteError(
        "Нельзя удалить сообщество, пока в нём есть документы. Сначала удалите все страницы.",
      );
    } else if (code.includes("Community.Delete") || response.status === 403) {
      setDeleteError("Удалить сообщество может только его владелец");
    } else if (response.status === 404) {
      setDeleteError("Сообщество не найдено или у вас нет к нему доступа");
    } else {
      setDeleteError(
        problem?.detail && problem.detail.length <= 160
          ? problem.detail
          : "Не удалось удалить сообщество. Попробуйте ещё раз",
      );
    }
  }

  const nameUnchanged = nameValue.trim() === communityName;
  const deleteMatches = deleteConfirm === communityName;

  return (
    <div
      className="min-h-screen"
      style={{ background: "var(--bg)", color: "var(--text)" }}
    >
      <AppHeader username={me?.username ?? null} />

      <main className="mx-auto max-w-[820px] px-4 pb-16 pt-12 md:px-8">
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
              Войдите снова, чтобы открыть настройки.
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
        ) : loadState === "loading" ? (
          <div aria-hidden className="mt-8 space-y-4">
            <span className="sr-only" role="status">
              Загружаем настройки
            </span>
            <div className="skeleton w-56" style={{ height: "30px" }} />
            <div className="skeleton w-full" style={{ height: "160px" }} />
            <div className="skeleton w-full" style={{ height: "140px" }} />
          </div>
        ) : loadState === "error" ? (
          <p
            className="notice notice-error mt-8 flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
            role="alert"
          >
            <span className="flex items-start gap-2">
              <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
              Не удалось загрузить настройки. Попробуйте ещё раз.
            </span>
            <button
              type="button"
              className="btn btn-secondary"
              onClick={() => window.location.reload()}
            >
              Повторить
            </button>
          </p>
        ) : (
          <>
            <h1 className="mt-4 text-[24px] font-semibold leading-[30px]">
              Настройки сообщества
            </h1>
            <p className="muted mt-2">{communityName}</p>

            <section className="card mt-8" aria-labelledby="rename-title">
              <h2
                id="rename-title"
                className="text-[18px] font-semibold leading-[24px]"
              >
                Название
              </h2>
              <form onSubmit={onRename} noValidate className="mt-4 max-w-[480px]">
                <label className="label" htmlFor="community-name">
                  Название сообщества
                </label>
                <input
                  id="community-name"
                  className="input"
                  autoComplete="off"
                  value={nameValue}
                  disabled={!canManage || namePending}
                  onChange={(event) => {
                    setNameValue(event.target.value);
                    if (nameError) setNameError(null);
                    if (nameSaved) setNameSaved(false);
                  }}
                  onBlur={() =>
                    setNameError((prev) =>
                      nameValue.trim() ? prev : "Укажите название сообщества",
                    )
                  }
                  aria-invalid={nameError ? true : undefined}
                  aria-describedby={
                    nameError
                      ? "community-name-error community-name-hint"
                      : "community-name-hint"
                  }
                />
                <p id="community-name-hint" className="field-hint">
                  От {NAME_MIN} до {NAME_MAX} символов.
                  {!canManage &&
                    " Переименовывать могут участники с правом управления сообществом."}
                </p>
                {nameError && (
                  <p id="community-name-error" className="field-error" role="alert">
                    {nameError}
                  </p>
                )}
                {nameSaved && !nameError && (
                  <p
                    className="mt-2 flex items-center gap-2 text-[13px] leading-[18px]"
                    role="status"
                    style={{ color: "var(--success)" }}
                  >
                    <CircleCheck size={14} aria-hidden />
                    Название сохранено
                  </p>
                )}
                {canManage && (
                  <button
                    type="submit"
                    className="btn btn-primary mt-4"
                    disabled={namePending || nameUnchanged}
                    aria-busy={namePending}
                  >
                    {namePending ? "Сохраняем…" : "Сохранить название"}
                  </button>
                )}
              </form>
            </section>

            <section
              className="card mt-6"
              aria-labelledby="leave-title"
              style={{ borderColor: "var(--danger)" }}
            >
              <h2
                id="leave-title"
                className="text-[18px] font-semibold leading-[24px]"
              >
                Покинуть сообщество
              </h2>
              <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
                Вы потеряете доступ к страницам и голосованиям сообщества. Ваши
                ожидающие голоса в открытых предложениях будут сняты.
              </p>
              <div className="mt-4 flex flex-wrap items-center gap-3">
                <button
                  type="button"
                  className="btn btn-danger"
                  disabled={isOwner}
                  aria-describedby={isOwner ? "leave-owner-hint" : undefined}
                  onClick={() => {
                    setLeaveError(null);
                    setLeaveOpen(true);
                  }}
                >
                  <LogOut size={16} aria-hidden />
                  Покинуть сообщество
                </button>
                {isOwner && (
                  <span
                    id="leave-owner-hint"
                    className="muted"
                    role="note"
                  >
                    Владелец не может покинуть сообщество — сначала удалите его
                    ниже или передайте права.
                  </span>
                )}
              </div>
            </section>

            {isOwner && (
              <section
                className="card mt-6"
                aria-labelledby="delete-title"
                style={{ borderColor: "var(--danger)" }}
              >
                <h2
                  id="delete-title"
                  className="text-[18px] font-semibold leading-[24px]"
                  style={{ color: "var(--danger)" }}
                >
                  Удалить сообщество
                </h2>
                <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
                  Действие нельзя отменить. Сообщество можно удалить, только
                  если в нём нет ни одного документа.
                </p>
                <button
                  type="button"
                  className="btn btn-danger-solid mt-4"
                  onClick={() => {
                    setDeleteError(null);
                    setDeleteConfirm("");
                    setDeleteOpen(true);
                  }}
                >
                  <Trash2 size={16} aria-hidden />
                  Удалить сообщество
                </button>
              </section>
            )}

            <section className="mt-10" aria-labelledby="permissions-title">
              <h2
                id="permissions-title"
                className="flex items-center gap-2 text-[18px] font-semibold leading-[24px]"
              >
                <KeyRound size={18} aria-hidden />
                Разрешения <span className="muted text-[13px]">(справочно)</span>
              </h2>
              <p className="muted mt-1">
                Полный список разрешений системы — названия используются в
                правах ролей сообществ.
              </p>
              {permissionsFailed ? (
                <p className="muted mt-3">
                  Не удалось загрузить список разрешений.
                </p>
              ) : permissions.length === 0 ? (
                <div aria-hidden className="mt-3 space-y-2">
                  <div className="skeleton w-1/2" />
                </div>
              ) : (
                <ul className="mt-3 flex list-none flex-wrap gap-2 p-0">
                  {permissions.map((permission) => (
                    <li key={permission.id} className="badge role-reader mono">
                      {permission.name}
                    </li>
                  ))}
                </ul>
              )}
            </section>
          </>
        )}
      </main>

      <dialog
        ref={leaveDialogRef}
        className="modal"
        aria-labelledby="leave-confirm-title"
        onClose={() => setLeaveOpen(false)}
      >
        <h2
          id="leave-confirm-title"
          className="text-[18px] font-semibold leading-[24px]"
        >
          Покинуть сообщество?
        </h2>
        <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
          Вы потеряете доступ к «{communityName}». Ваши ожидающие голоса в
          открытых предложениях будут сняты — это может изменить исход
          голосований. Действие нельзя отменить.
        </p>
        {leaveError && (
          <p className="field-error mt-4" role="alert">
            {leaveError}
          </p>
        )}
        <div className="modal-actions">
          <button
            ref={leaveCancelRef}
            type="button"
            className="btn btn-ghost"
            disabled={leavePending}
            onClick={closeLeaveDialog}
          >
            Остаться
          </button>
          <button
            type="button"
            className="btn btn-danger-solid"
            disabled={leavePending}
            aria-busy={leavePending}
            onClick={() => void submitLeave()}
          >
            {leavePending ? "Покидаем…" : "Покинуть сообщество"}
          </button>
        </div>
      </dialog>

      <dialog
        ref={deleteDialogRef}
        className="modal"
        aria-labelledby="delete-confirm-title"
        onClose={() => setDeleteOpen(false)}
      >
        <h2
          id="delete-confirm-title"
          className="text-[18px] font-semibold leading-[24px]"
          style={{ color: "var(--danger)" }}
        >
          Удалить сообщество?
        </h2>
        <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
          Действие нельзя отменить. Чтобы подтвердить, введите название
          сообщества:{" "}
          <strong style={{ color: "var(--text)" }}>{communityName}</strong>
        </p>

        <div className="mt-4">
          <label className="label" htmlFor="delete-confirm-input">
            Название сообщества
          </label>
          <input
            id="delete-confirm-input"
            ref={deleteInputRef}
            className="input"
            autoComplete="off"
            value={deleteConfirm}
            disabled={deletePending}
            onChange={(event) => {
              setDeleteConfirm(event.target.value);
              if (deleteError) setDeleteError(null);
            }}
            aria-invalid={deleteError ? true : undefined}
            aria-describedby={deleteError ? "delete-error" : undefined}
          />
        </div>

        {deleteError && (
          <p id="delete-error" className="field-error mt-3" role="alert">
            {deleteError}
          </p>
        )}

        <div className="modal-actions">
          <button
            ref={deleteCancelRef}
            type="button"
            className="btn btn-ghost"
            disabled={deletePending}
            onClick={closeDeleteDialog}
          >
            Отмена
          </button>
          <button
            type="button"
            className="btn btn-danger-solid"
            disabled={deletePending || !deleteMatches}
            aria-busy={deletePending}
            onClick={() => void submitDelete()}
          >
            {deletePending ? "Удаляем…" : "Удалить сообщество"}
          </button>
        </div>
      </dialog>
    </div>
  );
}
