import type { ReactNode } from "react";
import Link from "next/link";
import { ShieldCheck } from "lucide-react";
import { ThemeToggle } from "@/components/theme-toggle";

export function AuthShell({
  title,
  intro,
  children,
}: {
  title: string;
  intro: string;
  children: ReactNode;
}) {
  return (
    <div
      className="flex min-h-screen flex-col"
      style={{ background: "var(--bg)", color: "var(--text)" }}
    >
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
            aria-hidden
          >
            <ShieldCheck size={16} />
          </span>
          DocForce
        </Link>
        <ThemeToggle />
      </header>

      <main className="flex flex-1 justify-center px-4 pb-16 pt-12 md:pt-16">
        <div className="w-full max-w-[360px]">
          <h1 className="text-[24px] font-semibold leading-[30px]">{title}</h1>
          <p
            className="mt-2 text-[14px] leading-[20px]"
            style={{ color: "var(--muted)" }}
          >
            {intro}
          </p>
          <div className="mt-8">{children}</div>
        </div>
      </main>
    </div>
  );
}
