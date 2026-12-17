"use client";

import { useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { Inbox, LogOut, ShieldCheck } from "lucide-react";
import { ThemeToggle } from "@/components/theme-toggle";
import { usePendingVotesCount } from "@/lib/use-pending-votes-count";

export function AppHeader({
  username,
  showNav = false,
  profileActive = false,
}: {
  username?: string | null;
  showNav?: boolean;
  profileActive?: boolean;
}) {
  const router = useRouter();
  const [loggingOut, setLoggingOut] = useState(false);
  const pendingVotes = usePendingVotesCount(Boolean(username));
  const pendingCount = pendingVotes.data ?? 0;

  async function onLogout() {
    setLoggingOut(true);
    try {
      await fetch("/api/auth/logout", { method: "POST" });
    } catch {
      // Cookie очистит следующий запрос; выходим в любом случае.
    }
    router.push("/");
    router.refresh();
  }

  const initial = username?.trim() ? username.trim().charAt(0).toUpperCase() : "?";

  return (
    <header
      className="sticky top-0 z-10"
      style={{
        height: "48px",
        background: "var(--bg)",
        borderBottom: "1px solid var(--border)",
      }}
    >
      <div className="mx-auto flex h-full max-w-[1120px] items-center justify-between gap-4 px-4 md:px-8">
        <Link
          href="/"
          className="inline-flex items-center gap-2 text-[15px] font-semibold leading-[22px]"
          style={{ color: "var(--text)", textDecoration: "none" }}
          aria-label="DocForce — главная"
        >
          <span
            className="inline-flex h-7 w-7 items-center justify-center"
            style={{
              border: "1px solid var(--control)",
              borderRadius: "var(--r-control)",
              background: "var(--sunken)",
            }}
            aria-hidden
          >
            <ShieldCheck size={16} />
          </span>
          DocForce
        </Link>

        {showNav && (
          <nav className="hidden items-center gap-6 md:flex" aria-label="Основная">
            <a
              href="#communities"
              style={{ color: "var(--muted)", textDecoration: "none" }}
            >
              Сообщества
            </a>
            <a href="#pending" style={{ color: "var(--muted)", textDecoration: "none" }}>
              Голосование
            </a>
            <a href="#mine" style={{ color: "var(--muted)", textDecoration: "none" }}>
              Мои предложения
            </a>
          </nav>
        )}

        <div className="flex items-center gap-2">
          {pendingCount > 0 && (
            <Link
              href="/inbox"
              className="btn btn-ghost relative"
              style={{ minWidth: "44px", padding: "0 10px" }}
              aria-label={`Ждут вашего голоса: ${pendingCount}`}
              title={`Ждут вашего голоса: ${pendingCount}`}
            >
              <Inbox size={20} aria-hidden />
              <span
                aria-hidden
                className="absolute inline-flex items-center justify-center"
                style={{
                  top: "2px",
                  right: "2px",
                  minWidth: "18px",
                  height: "18px",
                  padding: "0 5px",
                  borderRadius: "999px",
                  background: "var(--danger)",
                  color: "#fff",
                  fontSize: "11px",
                  fontWeight: 700,
                  lineHeight: 1,
                }}
              >
                {pendingCount > 99 ? "99+" : pendingCount}
              </span>
            </Link>
          )}
          <Link
            href="/profile"
            className="inline-flex items-center gap-2"
            style={{ color: "var(--text)", textDecoration: "none" }}
            aria-current={profileActive ? "page" : undefined}
            aria-label={username ? `Профиль: ${username}` : "Профиль"}
            title={username ? `Профиль: ${username}` : "Профиль"}
          >
            <span
              className="inline-flex h-7 w-7 shrink-0 items-center justify-center text-[13px] font-semibold"
              style={{
                borderRadius: "50%",
                background: "var(--sunken)",
                border: "1px solid var(--control)",
                color: "var(--text)",
              }}
              aria-hidden
            >
              {initial}
            </span>
            {username && (
              <span
                className="mono hidden max-w-[140px] truncate sm:inline"
                style={{ color: "var(--muted)" }}
              >
                {username}
              </span>
            )}
          </Link>
          <ThemeToggle />
          <button
            type="button"
            className="btn btn-ghost"
            onClick={onLogout}
            disabled={loggingOut}
            aria-busy={loggingOut}
          >
            <LogOut size={16} aria-hidden />
            <span className="hidden sm:inline">
              {loggingOut ? "Выходим…" : "Выйти"}
            </span>
          </button>
        </div>
      </div>
    </header>
  );
}
