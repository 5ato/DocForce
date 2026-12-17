"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import {
  CircleAlert,
  CircleCheck,
  Clock,
  Link2,
  LogIn,
  ShieldCheck,
  UserPlus,
} from "lucide-react";
import { AppHeader } from "@/components/layout/app-header";
import { ThemeToggle } from "@/components/theme-toggle";
import { NETWORK_ERROR_TEXT, type ProblemDetails } from "@/lib/auth-client";
import type { InvitationPreviewDTO, UserDTO } from "@/lib/api-types";
import { daysLeftText, formatDate } from "@/lib/format-date";

type LoadState = "loading" | "guest" | "ready" | "invalid" | "error";

async function readProblem(response: Response): Promise<ProblemDetails | null> {
  try {
    return (await response.json()) as ProblemDetails;
  } catch {
    return null;
  }
}

function problemCode(problem: ProblemDetails | null): string {
  return `${problem?.title ?? ""} ${problem?.detail ?? ""}`;
}

export function InvitePage({ token }: { token: string }) {
  const router = useRouter();

  const [me, setMe] = useState<UserDTO | null>(null);
  const [state, setState] = useState<LoadState>("loading");
  const [preview, setPreview] = useState<InvitationPreviewDTO | null>(null);

  const [joinPending, setJoinPending] = useState(false);
  const [joinError, setJoinError] = useState<string | null>(null);
  const [alreadyMemberError, setAlreadyMemberError] = useState(false);

  const returnTo = `/invite/${token}`;
  const loginHref = `/login?returnTo=${encodeURIComponent(returnTo)}`;
  const registerHref = `/register?returnTo=${encodeURIComponent(returnTo)}`;

  type LoadResult =
    | { kind: "guest" }
    | { kind: "invalid" }
    | { kind: "error" }
    | { kind: "ready"; me: UserDTO; preview: InvitationPreviewDTO };

  // Чистая fetch-функция без setState: состояние применяем в .then()
  // колбэке эффекта (правило set-state-in-effect).
  const fetchInvite = useCallback(async (): Promise<LoadResult> => {
    let meResponse: Response;
    try {
      meResponse = await fetch("/api/users/me");
    } catch {
      return { kind: "error" };
    }
    if (meResponse.status === 401) return { kind: "guest" };
    if (!meResponse.ok) return { kind: "error" };

    let currentUser: UserDTO;
    try {
      currentUser = (await meResponse.json()) as UserDTO;
    } catch {
      return { kind: "error" };
    }

    let previewResponse: Response;
    try {
      previewResponse = await fetch(
        `/api/invitations/by-token/${encodeURIComponent(token)}`,
      );
    } catch {
      return { kind: "error" };
    }

    if (previewResponse.status === 401) return { kind: "guest" };
    if (previewResponse.status === 404 || previewResponse.status === 400) {
      return { kind: "invalid" };
    }
    if (!previewResponse.ok) return { kind: "error" };

    try {
      const previewData =
        (await previewResponse.json()) as InvitationPreviewDTO;
      return { kind: "ready", me: currentUser, preview: previewData };
    } catch {
      return { kind: "error" };
    }
  }, [token]);

  const applyLoadResult = useCallback((result: LoadResult) => {
    if (result.kind === "guest") {
      setMe(null);
      setPreview(null);
      setState("guest");
    } else if (result.kind === "invalid") {
      setState("invalid");
    } else if (result.kind === "error") {
      setState("error");
    } else {
      setMe(result.me);
      setPreview(result.preview);
      setState("ready");
    }
  }, []);

  useEffect(() => {
    let cancelled = false;
    void fetchInvite().then((result) => {
      if (!cancelled) applyLoadResult(result);
    });
    return () => {
      cancelled = true;
    };
  }, [fetchInvite, applyLoadResult]);

  async function onJoin() {
    if (!preview || joinPending) return;
    setJoinError(null);
    setAlreadyMemberError(false);
    setJoinPending(true);

    let response: Response;
    try {
      response = await fetch(
        `/api/invitations/by-token/${encodeURIComponent(token)}/accept`,
        { method: "POST" },
      );
    } catch {
      setJoinPending(false);
      setJoinError(NETWORK_ERROR_TEXT);
      return;
    }

    if (response.ok) {
      router.push(`/c/${preview.communityId}`);
      router.refresh();
      return;
    }

    setJoinPending(false);

    if (response.status === 401) {
      setMe(null);
      setPreview(null);
      setState("guest");
      return;
    }

    const problem = await readProblem(response);
    const code = problemCode(problem);

    if (
      code.includes("Members.Already") ||
      code.includes("Already.Member") ||
      response.status === 409
    ) {
      setAlreadyMemberError(true);
      return;
    }
    if (
      code.includes("Invitation.NotValid") ||
      code.includes("Invitation.NotFound") ||
      code.includes("Invitation.Token") ||
      code.includes("Invitation.Expired") ||
      response.status === 404 ||
      response.status === 410
    ) {
      setState("invalid");
      return;
    }
    if (response.status === 403) {
      setJoinError("У вас нет прав принять это приглашение");
      return;
    }
    setJoinError(
      response.status === 502
        ? NETWORK_ERROR_TEXT
        : "Не удалось вступить в сообщество. Попробуйте ещё раз",
    );
  }

  const communityHref = preview ? `/c/${preview.communityId}` : "/home";

  return (
    <div
      className="min-h-screen"
      style={{ background: "var(--bg)", color: "var(--text)" }}
    >
      {state === "guest" ? (
        <header
          className="flex items-center justify-between px-4 md:px-8"
          style={{
            height: "48px",
            borderBottom: "1px solid var(--border)",
          }}
        >
          <Link
            href="/"
            className="inline-flex items-center gap-2 text-[15px] font-semibold leading-[22px]"
            style={{ color: "var(--text)", textDecoration: "none" }}
            aria-label="DocForce — на главную"
          >
            <span
              className="inline-flex h-7 w-7 items-center justify-center"
              style={{
                border: "1px solid var(--control)",
                borderRadius: "var(--r-control)",
                background: "var(--sunken)",
              }}
            >
              <ShieldCheck size={16} />
            </span>
            DocForce
          </Link>
          <ThemeToggle />
        </header>
      ) : (
        <AppHeader username={me?.username ?? null} />
      )}

      <main className="mx-auto max-w-[560px] px-4 pb-16 pt-12 md:px-8">
        {state === "loading" && (
          <div aria-hidden className="space-y-4">
            <span className="sr-only" role="status">
              Загружаем приглашение
            </span>
            <div className="skeleton w-2/3" style={{ height: "30px" }} />
            <div className="skeleton w-full" style={{ height: "160px" }} />
          </div>
        )}

        {state === "guest" && (
          <section className="card text-center" aria-labelledby="invite-guest-title">
            <Link2
              size={32}
              aria-hidden
              className="mx-auto"
              style={{ color: "var(--muted)" }}
            />
            <h1
              id="invite-guest-title"
              className="mt-4 text-[24px] font-semibold leading-[30px]"
            >
              Приглашение в сообщество
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Войдите или зарегистрируйтесь, чтобы принять приглашение и
              вступить в сообщество.
            </p>
            <div className="mt-6 flex flex-col gap-2">
              <Link href={loginHref} className="btn btn-primary w-full">
                <LogIn size={16} aria-hidden />
                Войти
              </Link>
              <Link href={registerHref} className="btn btn-secondary w-full">
                <UserPlus size={16} aria-hidden />
                Зарегистрироваться
              </Link>
            </div>
          </section>
        )}

        {state === "invalid" && (
          <section className="card text-center" aria-labelledby="invite-invalid-title">
            <CircleAlert
              size={32}
              aria-hidden
              className="mx-auto"
              style={{ color: "var(--danger)" }}
            />
            <h1
              id="invite-invalid-title"
              className="mt-4 text-[24px] font-semibold leading-[30px]"
            >
              Ссылка недействительна или истекла
            </h1>
            <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
              Это приглашение не найдено, уже отозвано или срок его действия
              вышел. Попросите новую ссылку у того, кто вас приглашал.
            </p>
            <Link href="/home" className="btn btn-secondary mt-6">
              На главную
            </Link>
          </section>
        )}

        {state === "error" && (
          <p
            className="notice notice-error flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
            role="alert"
          >
            <span className="flex items-start gap-2">
              <CircleAlert size={16} aria-hidden className="mt-[1px] shrink-0" />
              Не удалось загрузить приглашение. Попробуйте ещё раз.
            </span>
            <button
              type="button"
              className="btn btn-secondary"
              onClick={() => {
                setState("loading");
                void fetchInvite().then(applyLoadResult);
              }}
            >
              Повторить
            </button>
          </p>
        )}

        {state === "ready" && preview && (
          <section className="card" aria-labelledby="invite-title">
            <h1
              id="invite-title"
              className="text-[24px] font-semibold leading-[30px]"
            >
              Приглашение в сообщество
            </h1>
            <p className="mt-3 text-[16px] leading-[24px]">
              Вас приглашают в{" "}
              <strong>{preview.communityName}</strong> с ролью{" "}
              <strong>{preview.roleName}</strong>.
            </p>
            {preview.expiresAt && (
              <p className="muted mt-2 flex items-center gap-2">
                <Clock size={14} aria-hidden />
                Ссылка действует до{" "}
                <time dateTime={preview.expiresAt}>
                  {formatDate(preview.expiresAt)}
                </time>
                {` (${daysLeftText(preview.expiresAt)})`}
              </p>
            )}

            {preview.alreadyMember ? (
              <>
                <p
                  className="notice mt-6 flex items-start gap-2 text-[13px] leading-[18px]"
                  role="status"
                  style={{
                    background: "var(--success-soft)",
                    borderColor: "var(--success)",
                  }}
                >
                  <CircleCheck
                    size={16}
                    aria-hidden
                    className="mt-[1px] shrink-0"
                  />
                  <span>Вы уже участник этого сообщества.</span>
                </p>
                <Link href={communityHref} className="btn btn-primary mt-6 w-full">
                  Перейти в сообщество
                </Link>
              </>
            ) : (
              <>
                {alreadyMemberError && (
                  <p
                    className="notice mt-6 flex flex-wrap items-center justify-between gap-2 text-[13px] leading-[18px]"
                    role="alert"
                    style={{
                      background: "var(--warning-soft)",
                      borderColor: "var(--warning)",
                    }}
                  >
                    <span className="flex items-start gap-2">
                      <CircleAlert
                        size={16}
                        aria-hidden
                        className="mt-[1px] shrink-0"
                      />
                      <span>Вы уже участник этого сообщества.</span>
                    </span>
                    <Link href={communityHref} className="btn btn-secondary">
                      Перейти в сообщество
                    </Link>
                  </p>
                )}
                {joinError && (
                  <p className="field-error mt-4" role="alert">
                    {joinError}
                  </p>
                )}
                <button
                  type="button"
                  className="btn btn-primary mt-6 w-full"
                  disabled={joinPending}
                  aria-busy={joinPending}
                  onClick={() => void onJoin()}
                >
                  {joinPending ? "Вступаем…" : "Вступить в сообщество"}
                </button>
              </>
            )}
          </section>
        )}
      </main>
    </div>
  );
}
