import type { Metadata } from "next";
import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import Link from "next/link";
import {
  ArrowRight,
  Check,
  CircleCheck,
  CircleDot,
  CircleX,
  Crown,
  FileText,
  GitPullRequest,
  History,
  KeyRound,
  Link2,
  Minus,
  ShieldCheck,
  TimerOff,
  Undo2,
  Users,
  Vote,
} from "lucide-react";
import { ThemeToggle } from "@/components/theme-toggle";
import { VoteDemo } from "@/components/vote-demo";

// Роут решает по cookie из запроса (гость/авторизованный), поэтому
// должен рендериться на запрос, а не пререндериться на сборке.
export const instant = false;

export const metadata: Metadata = {
  title: "DocForce — база знаний с групповым согласованием правок",
  description:
    "Правка страницы в DocForce вступает в силу только после единогласного одобрения голосующих. Предложения вместо прямых правок, версии, роли и приглашения по ссылке.",
};

const PRINCIPLES = [
  {
    icon: ShieldCheck,
    title: "Никаких тихих правок",
    text: "Существующую страницу нельзя изменить напрямую. Любая правка сначала становится предложением с полным новым текстом.",
  },
  {
    icon: Users,
    title: "Единогласие голосующих",
    text: "При создании предложения фиксируется снимок голосующих. Новая версия появляется только когда все одобрили, а один отказ закрывает предложение.",
  },
  {
    icon: History,
    title: "История не переписывается",
    text: "Принятое предложение создаёт версию N+1. Откат — это новое предложение со старым текстом, а не переписывание прошлого.",
  },
] as const;

const STEPS = [
  {
    number: "01",
    icon: Users,
    title: "Создайте сообщество",
    text: "Вы становитесь владельцем и участником с ролью Maintainer. Вместе с сообществом создаются роли Reader, Contributor и Maintainer.",
  },
  {
    number: "02",
    icon: FileText,
    title: "Создайте первую страницу",
    text: "Первая версия v1 появляется сразу, без согласования. Дальше страница меняется только через предложения.",
  },
  {
    number: "03",
    icon: GitPullRequest,
    title: "Предложите правку",
    text: "Укажите название, описание, срок голосования и полный новый текст. Предложение делается от текущей версии страницы.",
  },
  {
    number: "04",
    icon: Vote,
    title: "Дождитесь единогласия",
    text: "Голосующие одобряют или отклоняют правку. После последнего голоса «за» создаётся версия N+1 и становится текущей.",
  },
] as const;

const FEATURES = [
  {
    icon: GitPullRequest,
    title: "Предложения вместо прямых правок",
    text: "Автор предлагает полный текст страницы, а не патч. Видно, что именно изменится, кто предложил и на основе какой версии.",
  },
  {
    icon: Vote,
    title: "Снимок голосующих",
    text: "В момент создания по каждому голосующему фиксируется строка голоса. Смена роли во время голосования состав этого предложения не меняет.",
  },
  {
    icon: ShieldCheck,
    title: "Защита от устаревшей базы",
    text: "Если за время голосования страница уже изменилась, предложение становится устаревшим и не затирает чужую правку. Новое предложение от старой базы получит конфликт.",
  },
  {
    icon: History,
    title: "Версии и откат без переписывания",
    text: "Каждая принятая правка — новая версия с родителем предыдущей. Откат к старой версии тоже идёт через голосование и создаёт версию N+1.",
  },
  {
    icon: KeyRound,
    title: "Роли и разрешения",
    text: "Предлагать правки могут шире, чем голосовать: по умолчанию голосуют только Maintainer-ы. Права проверяются по разрешениям, а не по названию роли.",
  },
  {
    icon: Link2,
    title: "Приглашения по ссылке",
    text: "Ссылка заранее привязана к роли, сроку и необязательному лимиту использований. Владелец может в любой момент отозвать приглашение.",
  },
] as const;

const STATUSES = [
  {
    key: "open",
    label: "Открыто",
    icon: CircleDot,
    meaning: "Идёт голосование, страница ещё показывает прежнюю версию.",
    outcome: "Ждём голосов из снимка до срока.",
  },
  {
    key: "approved",
    label: "Принято",
    icon: CircleCheck,
    meaning: "Все голосующие одобрили, отказов нет.",
    outcome: "Создаётся версия N+1, остальные открытые предложения устаревают.",
  },
  {
    key: "rejected",
    label: "Отклонено",
    icon: CircleX,
    meaning: "Хотя бы один голосующий отклонил предложение с комментарием.",
    outcome: "Закрывается сразу, версия страницы не меняется.",
  },
  {
    key: "withdrawn",
    label: "Отозвано",
    icon: Undo2,
    meaning: "Автор сам отозвал своё открытое предложение.",
    outcome: "Голосование прекращается, страница не меняется.",
  },
  {
    key: "expired",
    label: "Истекло",
    icon: TimerOff,
    meaning: "Вышел срок голосования или не осталось голосующих.",
    outcome: "Молчание не считается согласием, версия не создаётся.",
  },
  {
    key: "outdated",
    label: "Устарело",
    icon: History,
    meaning: "База предложения больше не является текущей версией.",
    outcome: "Принять нельзя: сначала перенесите правку на новую версию.",
  },
] as const;

const ROLES = [
  {
    name: "Reader",
    badgeClass: "role-reader",
    read: true,
    propose: false,
    vote: false,
    create: false,
    manage: false,
    note: "Читает страницы и предложения.",
  },
  {
    name: "Contributor",
    badgeClass: "role-contributor",
    read: true,
    propose: true,
    vote: false,
    create: false,
    manage: false,
    note: "Предлагает правки и откаты, но не голосует.",
  },
  {
    name: "Maintainer",
    badgeClass: "role-maintainer",
    read: true,
    propose: true,
    vote: true,
    create: true,
    manage: true,
    note: "Голосует, создаёт и удаляет страницы, управляет участниками.",
  },
] as const;

function SectionHeading({
  title,
  lead,
}: {
  title: string;
  lead: string;
}) {
  return (
    <div className="max-w-[68ch]">
      <h2 className="text-[24px] font-semibold leading-[30px]">{title}</h2>
      <p className="mt-2 text-base leading-[24px]" style={{ color: "var(--muted)" }}>
        {lead}
      </p>
    </div>
  );
}

function CapabilityCell({ value }: { value: boolean }) {
  return value ? (
    <span className="inline-flex items-center gap-2">
      <CircleCheck size={16} aria-hidden style={{ color: "var(--success)" }} />
      <span className="sr-only">да</span>
    </span>
  ) : (
    <span className="inline-flex items-center gap-2">
      <Minus size={16} aria-hidden style={{ color: "var(--muted)" }} />
      <span className="sr-only">нет</span>
    </span>
  );
}

export default async function HomePage() {
  // Авторизованных уводим на их главную, гостям показываем лендинг.
  // Имена cookie совпадают с ACCESS_COOKIE / REFRESH_COOKIE в lib/server/backend.ts.
  const cookieStore = await cookies();
  if (
    cookieStore.get("df_access")?.value ||
    cookieStore.get("df_refresh")?.value
  ) {
    redirect("/home");
  }
  return <LandingPage />;
}

function LandingPage() {
  return (
    <div className="min-h-screen" style={{ background: "var(--bg)", color: "var(--text)" }}>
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

          <nav className="hidden items-center gap-6 md:flex" aria-label="Основная">
            <a href="#how" style={{ color: "var(--muted)", textDecoration: "none" }}>
              Как это работает
            </a>
            <a href="#features" style={{ color: "var(--muted)", textDecoration: "none" }}>
              Возможности
            </a>
            <a href="#voting" style={{ color: "var(--muted)", textDecoration: "none" }}>
              Голосование
            </a>
            <a href="#roles" style={{ color: "var(--muted)", textDecoration: "none" }}>
              Роли
            </a>
          </nav>

          <div className="flex items-center gap-2">
            <ThemeToggle />
            <Link href="/login" className="btn btn-ghost hidden sm:inline-flex">
              Войти
            </Link>
            <Link href="/register" className="btn btn-primary">
              Создать сообщество
            </Link>
          </div>
        </div>
      </header>

      <main>
        {/* Hero */}
        <section className="mx-auto max-w-[1120px] px-4 pb-16 pt-12 md:px-8 md:pt-16">
          <div className="grid items-center gap-12 lg:grid-cols-[1.05fr_0.95fr]">
            <div>
              <p
                className="mono inline-flex items-center gap-2 px-2 py-1"
                style={{
                  background: "var(--sunken)",
                  border: "1px solid var(--border)",
                  borderRadius: "var(--r-control)",
                  color: "var(--muted)",
                }}
              >
                командная база знаний <span aria-hidden>·</span> /deploy-guide{" "}
                <span aria-hidden>·</span> v7
              </p>

              <h1 className="mt-6 max-w-[16ch] text-[40px] font-semibold leading-[48px] md:text-[52px] md:leading-[60px]">
                Правка страницы вступает в силу только единогласно
              </h1>

              <p
                className="mt-6 max-w-[56ch] text-base leading-[26px]"
                style={{ color: "var(--muted)" }}
              >
                В DocForce нельзя тихо переписать регламент одной правкой.
                Любое изменение — это предложение с полным новым текстом: оно
                станет новой версией, только если все голосующие одобрят.
                Один голос «против» — и предложение закрыто.
              </p>

              <ul className="mt-6 list-none space-y-2 p-0 text-[14px] leading-[20px]">
                {[
                  "Предложение вместо прямой правки существующей страницы",
                  "Один отказ с комментарием сразу останавливает изменение",
                  "Каждая принятая правка — новая версия, история сохраняется",
                ].map((item) => (
                  <li key={item} className="flex items-start gap-2">
                    <CircleCheck
                      size={16}
                      aria-hidden
                      className="mt-[2px] shrink-0"
                      style={{ color: "var(--success)" }}
                    />
                    <span>{item}</span>
                  </li>
                ))}
              </ul>

              <div className="mt-8 flex flex-wrap items-center gap-2">
                <Link href="/register" className="btn btn-primary">
                  Создать сообщество
                  <ArrowRight size={16} aria-hidden />
                </Link>
                <a href="#how" className="btn btn-secondary">
                  Как работает голосование
                </a>
              </div>

              <p className="muted mt-4">
                Первая страница создаётся сразу в версии v1 — без согласования.
              </p>
            </div>

            <div>
              <VoteDemo />
              <p className="muted mt-3 text-center">
                Демо карточки предложения: попробуйте одобрить или отклонить
                правку.
              </p>
            </div>
          </div>
        </section>

        {/* Principles */}
        <section
          aria-label="Принципы DocForce"
          style={{ borderTop: "1px solid var(--border)", borderBottom: "1px solid var(--border)" }}
        >
          <div className="mx-auto grid max-w-[1120px] gap-8 px-4 py-12 md:grid-cols-3 md:px-8">
            {PRINCIPLES.map((item) => {
              const Icon = item.icon;
              return (
                <article key={item.title}>
                  <Icon size={16} aria-hidden style={{ color: "var(--link)" }} />
                  <h2 className="mt-3 text-[15px] font-semibold leading-[22px]">
                    {item.title}
                  </h2>
                  <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
                    {item.text}
                  </p>
                </article>
              );
            })}
          </div>
        </section>

        {/* How it works */}
        <section id="how" className="mx-auto max-w-[1120px] scroll-mt-16 px-4 py-16 md:px-8">
          <SectionHeading
            title="Как это работает"
            lead="От создания сообщества до принятой правки — четыре шага. Исправить страницу задним числом нельзя: меняется только текущая версия, и только после голосования."
          />

          <ol className="mt-8 grid list-none gap-4 p-0 md:grid-cols-2 lg:grid-cols-4">
            {STEPS.map((step) => {
              const Icon = step.icon;
              return (
                <li key={step.number} className="card">
                  <div className="flex items-center justify-between">
                    <span className="mono" style={{ color: "var(--muted)" }}>
                      {step.number}
                    </span>
                    <Icon size={16} aria-hidden style={{ color: "var(--link)" }} />
                  </div>
                  <h3 className="mt-4 text-[15px] font-semibold leading-[22px]">
                    {step.title}
                  </h3>
                  <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
                    {step.text}
                  </p>
                </li>
              );
            })}
          </ol>
        </section>

        {/* Features */}
        <section
          id="features"
          className="scroll-mt-16"
          style={{ background: "var(--surface)", borderTop: "1px solid var(--border)", borderBottom: "1px solid var(--border)" }}
        >
          <div className="mx-auto max-w-[1120px] px-4 py-16 md:px-8">
            <SectionHeading
              title="Возможности"
              lead="DocForce защищает согласованные тексты от случайных и спорных правок, но не мешает команде предлагать улучшения."
            />

            <div className="mt-8 grid gap-4 md:grid-cols-2 lg:grid-cols-3">
              {FEATURES.map((feature) => {
                const Icon = feature.icon;
                return (
                  <article key={feature.title} className="card">
                    <span
                      className="inline-flex h-8 w-8 items-center justify-center"
                      style={{
                        background: "var(--sunken)",
                        border: "1px solid var(--border)",
                        borderRadius: "var(--r-control)",
                      }}
                      aria-hidden
                    >
                      <Icon size={16} style={{ color: "var(--link)" }} />
                    </span>
                    <h3 className="mt-4 text-[15px] font-semibold leading-[22px]">
                      {feature.title}
                    </h3>
                    <p className="mt-2 leading-[20px]" style={{ color: "var(--muted)" }}>
                      {feature.text}
                    </p>
                  </article>
                );
              })}
            </div>
          </div>
        </section>

        {/* Voting statuses */}
        <section id="voting" className="mx-auto max-w-[1120px] scroll-mt-16 px-4 py-16 md:px-8">
          <SectionHeading
            title="Голосование и исходы"
            lead="Предложение открыто только до первого терминального исхода. Дальше оно не меняется: принятое создаёт новую версию, отклонённое или истёкшее — нет."
          />

          <div className="mt-8 overflow-x-auto">
            <table className="table min-w-[640px]">
              <thead>
                <tr>
                  <th scope="col">Статус</th>
                  <th scope="col">Что значит</th>
                  <th scope="col">Что происходит со страницей</th>
                </tr>
              </thead>
              <tbody>
                {STATUSES.map((status) => {
                  const Icon = status.icon;
                  return (
                    <tr key={status.key}>
                      <td>
                        <span className={`badge status-${status.key}`}>
                          <Icon size={14} aria-hidden />
                          {status.label}
                        </span>
                      </td>
                      <td>{status.meaning}</td>
                      <td style={{ color: "var(--muted)" }}>{status.outcome}</td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>

          <p className="mt-4 max-w-[68ch] text-[13px] leading-[18px]" style={{ color: "var(--muted)" }}>
            Отклонить можно только с комментарием, а своё предложение автор
            может отозвать, пока оно открыто. Если владелец снимает
            незавершённого голосующего, остальные голоса пересчитываются по
            тем же правилам.
          </p>
        </section>

        {/* Roles */}
        <section
          id="roles"
          className="scroll-mt-16"
          style={{ borderTop: "1px solid var(--border)" }}
        >
          <div className="mx-auto max-w-[1120px] px-4 py-16 md:px-8">
            <SectionHeading
              title="Роли внутри сообщества"
              lead="Право предлагать правки намеренно шире права голосовать: так единогласие не парализует работу команды. Рекомендуется держать голосующих Maintainer-ов в пределах 3–5 человек."
            />

            <div className="mt-8 overflow-x-auto">
              <table className="table min-w-[720px]">
                <thead>
                  <tr>
                    <th scope="col">Роль</th>
                    <th scope="col">Читает</th>
                    <th scope="col">Предлагает правки</th>
                    <th scope="col">Голосует</th>
                    <th scope="col">Создаёт страницы</th>
                    <th scope="col">Управляет участниками</th>
                  </tr>
                </thead>
                <tbody>
                  {ROLES.map((role) => (
                    <tr key={role.name}>
                      <th scope="row">
                        <span className={`badge ${role.badgeClass}`}>{role.name}</span>
                        {role.name === "Maintainer" && (
                          <span className="muted ml-2 inline-flex items-center gap-1 align-middle">
                            <Crown size={14} aria-hidden /> у владельца — отдельно
                          </span>
                        )}
                        <span className="muted block font-normal">
                          {role.note}
                        </span>
                      </th>
                      <td>
                        <CapabilityCell value={role.read} />
                      </td>
                      <td>
                        <CapabilityCell value={role.propose} />
                      </td>
                      <td>
                        <CapabilityCell value={role.vote} />
                      </td>
                      <td>
                        <CapabilityCell value={role.create} />
                      </td>
                      <td>
                        <CapabilityCell value={role.manage} />
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="mt-6 grid gap-2 text-[13px] leading-[18px]" style={{ color: "var(--muted)" }}>
              <p className="flex items-start gap-2">
                <Check size={14} aria-hidden className="mt-[2px] shrink-0" style={{ color: "var(--success)" }} />
                <span>
                  Разрешения за ролями:{" "}
                  <span className="mono">ProposalCreate</span> — предлагать
                  правки, <span className="mono">ProposalVote</span> — попадать
                  в снимок голосующих, <span className="mono">DocumentCreate</span>{" "}
                  и <span className="mono">MemberManage</span> — страницы и
                  участники.
                </span>
              </p>
              <p className="flex items-start gap-2">
                <Crown size={14} aria-hidden className="mt-[2px] shrink-0" style={{ color: "var(--text)" }} />
                <span>
                  Владелец сообщества — Maintainer с дополнительными правами:
                  он удаляет сообщество и может снять голосующего с зависшего
                  предложения. Владельца нельзя исключить или лишить роли.
                </span>
              </p>
            </div>
          </div>
        </section>

        {/* CTA */}
        <section
          className="mx-auto max-w-[1120px] px-4 pb-16 md:px-8"
          aria-labelledby="cta-title"
        >
          <div
            className="px-4 py-12 text-center md:px-8"
            style={{
              background: "var(--surface)",
              border: "1px solid var(--border)",
              borderRadius: "var(--r-card)",
            }}
          >
            <h2 id="cta-title" className="text-[24px] font-semibold leading-[30px]">
              Создайте первое сообщество
            </h2>
            <p
              className="mx-auto mt-2 max-w-[52ch] leading-[20px]"
              style={{ color: "var(--muted)" }}
            >
              Зарегистрируйтесь, создайте сообщество и первую страницу в
              Markdown. Следующие правки уже будут идти через голосование.
            </p>
            <div className="mt-6 flex flex-wrap items-center justify-center gap-2">
              <Link href="/register" className="btn btn-primary">
                Создать сообщество
                <ArrowRight size={16} aria-hidden />
              </Link>
              <Link href="/login" className="btn btn-secondary">
                Войти
              </Link>
            </div>
          </div>
        </section>
      </main>

      <footer style={{ borderTop: "1px solid var(--border)" }}>
        <div className="mx-auto flex max-w-[1120px] flex-wrap items-center justify-between gap-4 px-4 py-6 md:px-8">
          <p className="inline-flex items-center gap-2 font-semibold">
            <ShieldCheck size={16} aria-hidden style={{ color: "var(--link)" }} />
            DocForce
            <span className="muted font-normal">
              командная база знаний с групповым согласованием правок
            </span>
          </p>
          <nav className="flex flex-wrap items-center gap-6" aria-label="Навигация в подвале">
            <a href="#how" style={{ color: "var(--muted)", textDecoration: "none" }}>
              Как это работает
            </a>
            <a href="#features" style={{ color: "var(--muted)", textDecoration: "none" }}>
              Возможности
            </a>
            <a href="#roles" style={{ color: "var(--muted)", textDecoration: "none" }}>
              Роли
            </a>
          </nav>
        </div>
      </footer>
    </div>
  );
}
