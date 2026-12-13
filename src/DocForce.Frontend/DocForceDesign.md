# DocForce: дизайн-система «Графит»

Документ для frontend-разработчика (Next.js). Он описывает, как выглядит и ведёт себя интерфейс DocForce. Бизнес-правила и API описаны в `README.md` проекта; если они расходятся с этим документом, правы бизнес-правила.

## Содержание

1. Принципы
2. Подключение
3. Цвета
4. Типографика
5. Отступы, сетка, форма, глубина
6. CSS: токены и компоненты
7. Правила компонентов
8. Статусы, голоса, роли
9. Каркас приложения и экраны
10. Конфликт версии (409)
11. Загрузка, пустые состояния, ошибки
12. Тексты интерфейса
13. Доступность
14. Чек-лист приёмки

---

## 1. Принципы

«Графит» это спокойный инструмент инженерной команды: почти монохромный, плотный в управлении и свободный вокруг текста.

1. **Главное на экране это текст документа.** Интерфейс вокруг него не соревнуется за внимание.
2. **Цвет несёт смысл.** Голубой означает ссылку, фокус или `Open`. Остальные цвета означают статус или результат действия. Декоративного цвета нет.
3. **Структуру создают отступы и тонкие линии.** Теней, градиентов и свечения нет.
4. **Одна primary-кнопка на область.** Она инверсная: светлая в тёмной теме, тёмная в светлой.
5. **Моноширинный шрифт только для машинных значений:** slug, номер версии, код, исходный Markdown, ссылка приглашения.
6. **Тёмная тема основная.** Светлая равноправна: каждый экран проверяется в обеих.
7. **Набранный текст не пропадает** ни при какой ошибке.

---

## 2. Подключение

### Файлы

```
app/
├── layout.tsx        шрифты и ThemeProvider
├── globals.css       содержимое раздела 6
components/
├── ui/               Button, Input, Badge, Card, Dialog, Tabs, Toast
└── domain/           StatusBadge, VoteList, RoleBadge, ConflictNotice, Markdown
```

### Шрифты и тема

```tsx
// app/layout.tsx
import { IBM_Plex_Sans, IBM_Plex_Mono } from "next/font/google";
import { ThemeProvider } from "next-themes";
import "./globals.css";

const sans = IBM_Plex_Sans({
  subsets: ["latin", "cyrillic"],
  weight: ["400", "500", "600"],
  variable: "--font-plex-sans",
});
const mono = IBM_Plex_Mono({
  subsets: ["latin", "cyrillic"],
  weight: ["400", "500"],
  variable: "--font-plex-mono",
});

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="ru" className={`${sans.variable} ${mono.variable}`} suppressHydrationWarning>
      <body>
        <ThemeProvider attribute="data-theme" defaultTheme="dark" enableSystem={false} disableTransitionOnChange>
          {children}
        </ThemeProvider>
      </body>
    </html>
  );
}
```

Переключатель темы находится в меню пользователя: «Тёмная» и «Светлая».

### Иконки

Библиотека `lucide-react`. Размер 16px в кнопках и навигации, 14px в бейджах, толщина линии по умолчанию. Кнопка только с иконкой обязана иметь `aria-label`.

### Если используется Tailwind v4

Добавьте после токенов, чтобы получить классы `bg-surface`, `text-muted`, `border-control`:

```css
@theme inline {
  --color-bg: var(--bg);
  --color-surface: var(--surface);
  --color-sunken: var(--sunken);
  --color-border: var(--border);
  --color-control: var(--control);
  --color-text: var(--text);
  --color-muted: var(--muted);
  --color-primary: var(--primary);
  --color-on-primary: var(--on-primary);
  --color-link: var(--link);
  --color-danger: var(--danger);
  --font-sans: var(--font-ui);
  --font-mono: var(--font-code);
}
```

Компонентные классы из раздела 6 оберните в `@layer components`, а базовые стили элементов в `@layer base`. Иначе они перебьют утилиты Tailwind.

---

## 3. Цвета

В компонентах используйте только переменные. HEX пишется один раз, в токенах.

### Основа

| Токен | Тёмная | Светлая | Назначение |
|---|---|---|---|
| `--bg` | `#0C0D0E` | `#FFFFFF` | фон страницы |
| `--surface` | `#141618` | `#FFFFFF` | карточки, поля, модалки |
| `--sunken` | `#1C1F22` | `#F4F5F6` | код, hover, disabled, активный пункт меню |
| `--border` | `#2B2F34` | `#E1E3E6` | разделители и рамки карточек |
| `--control` | `#6C737C` | `#80868F` | границы полей и secondary-кнопок |
| `--text` | `#F2F3F5` | `#0C0D0E` | основной текст |
| `--muted` | `#A8AFB8` | `#50565F` | подписи, метаданные |
| `--primary` | `#F2F3F5` | `#16181B` | заливка primary-кнопки |
| `--primary-hover` | `#D5D8DD` | `#33373C` | hover primary |
| `--on-primary` | `#0C0D0E` | `#FFFFFF` | текст на primary |
| `--link` | `#5CCBEF` | `#006684` | ссылки |
| `--focus` | `#5CCBEF` | `#007A9E` | кольцо фокуса |

`--border` и `--control` не взаимозаменяемы. `--border` почти незаметен и годится только там, где без него элемент всё равно понятен. Всё, во что можно ввести текст, обводится `--control`.

### Смысловые цвета

Каждый цвет это пара «текст / мягкий фон».

| Смысл | Токены | Тёмная | Светлая |
|---|---|---|---|
| Информация, `Open` | `--info` / `--info-soft` | `#5CCBEF` / `#0C2833` | `#006684` / `#E3F4F9` |
| Успех, `Approved` | `--success` / `--success-soft` | `#63D68F` / `#10291A` | `#12683A` / `#E7F5EC` |
| Ошибка, `Rejected` | `--danger` / `--danger-soft` | `#FF8A80` / `#331716` | `#B81D13` / `#FDECEA` |
| Предупреждение, `Expired` | `--warning` / `--warning-soft` | `#F5BD4F` / `#2E230A` | `#825000` / `#FDF2DA` |
| Нейтральный, `Withdrawn` | `--neutral` / `--neutral-soft` | `#A8AFB8` / `#202327` | `#50565F` / `#F0F1F3` |
| `Outdated` | `--outdated` / `--outdated-soft` | `#BCA6FF` / `#231D3A` | `#5B3FB5` / `#EFEBFC` |

Для опасной кнопки с заливкой: `--on-danger` (`#240504` / `#FFFFFF`) и `--danger-hover` (`#FFA69E` / `#91160E`).

---

## 4. Типографика

| Роль | Шрифт | Размер / интерлиньяж | Начертание |
|---|---|---|---|
| Заголовок экрана | IBM Plex Sans | 24 / 30 | 600 |
| Заголовок раздела | IBM Plex Sans | 18 / 24 | 600 |
| Заголовок карточки | IBM Plex Sans | 15 / 22 | 600 |
| Интерфейс | IBM Plex Sans | 14 / 20 | 400 |
| Кнопки | IBM Plex Sans | 14 | 600 |
| Метаданные, бейджи | IBM Plex Sans | 13 / 18 | 400, бейджи 600 |
| Текст документа | IBM Plex Sans | 16 / 1.65 | 400 |
| Заголовки в Markdown: h1, h2, h3 | IBM Plex Sans | 28, 22, 18 | 600 |
| Slug, версия, код, редактор | IBM Plex Mono | 13–14 / 1.7 | 400 |

- Обычный регистр везде. Заголовки и подписи не пишутся заглавными буквами.
- Выравнивание по левому краю. По центру только формы входа, приглашения и пустые состояния.
- Ширина текста документа не больше `68ch`.
- Меньше 13px не использовать.

---

## 5. Отступы, сетка, форма, глубина

### Шкала отступов

`4, 8, 12, 16, 24, 32, 48, 64` px. Других значений не вводить.

| Где | Значение |
|---|---|
| Между иконкой и текстом | 8 |
| Между подписью и полем | 4 |
| Между полями формы | 16 |
| Внутри карточки | 24 (мобильный 16) |
| Между блоками экрана | 32 |
| Поля страницы | 32 (мобильный 16) |
| Над заголовком экрана | 48 |

Плотность задаётся высотой элементов (32px), а воздух отступами между блоками. Не уплотняйте и то и другое сразу.

### Скругления

| Элемент | Радиус |
|---|---|
| Кнопки, поля, бейджи | 2px |
| Карточки, плашки, блоки кода | 4px |
| Модальные окна | 6px |
| Аватар | 50% |

Pill-форма не используется.

### Обводки и глубина

- Все линии толщиной 1px. Исключения: фокус и ошибка поля (2px), линия цитаты (3px).
- Теней нет нигде.
- Модалка отделяется обводкой `--control` и затемнением фона.
- Карточка нужна, когда блок это самостоятельный объект: сообщество, предложение, приглашение. Списки страниц и участников это строки с разделителями. Текст документа лежит прямо на фоне, без карточки.
- Карточки внутри карточек не вкладывать.

### Ширины и брейкпоинты

| Параметр | Значение |
|---|---|
| Высота шапки (закреплена сверху) | 48px |
| Ширина боковой панели | 240px |
| Максимальная ширина контента | 1120px |
| Формы входа и приглашения | 360px |
| Модалка | до 480px |
| `< 768px` | боковая панель в выезжающем меню, одна колонка |
| `768–1023px` | боковая панель видна, правая колонка уходит вниз |
| `≥ 1024px` | полный макет |

---

## 6. CSS: токены и компоненты

Скопируйте в `app/globals.css`.

```css
/* ===== Токены: тёмная тема по умолчанию ===== */
:root {
  color-scheme: dark;
  --bg:#0C0D0E; --surface:#141618; --sunken:#1C1F22;
  --border:#2B2F34; --control:#6C737C;
  --text:#F2F3F5; --muted:#A8AFB8;
  --primary:#F2F3F5; --primary-hover:#D5D8DD; --on-primary:#0C0D0E;
  --link:#5CCBEF; --focus:#5CCBEF;
  --danger:#FF8A80; --danger-hover:#FFA69E; --on-danger:#240504; --danger-soft:#331716;
  --success:#63D68F; --success-soft:#10291A;
  --warning:#F5BD4F; --warning-soft:#2E230A;
  --info:#5CCBEF; --info-soft:#0C2833;
  --neutral:#A8AFB8; --neutral-soft:#202327;
  --outdated:#BCA6FF; --outdated-soft:#231D3A;

  --r-control:2px; --r-card:4px; --r-modal:6px;
  --h-control:32px;
  --font-ui:var(--font-plex-sans, "IBM Plex Sans"), system-ui, sans-serif;
  --font-code:var(--font-plex-mono, "IBM Plex Mono"), ui-monospace, monospace;
}

:root[data-theme="light"] {
  color-scheme: light;
  --bg:#FFFFFF; --surface:#FFFFFF; --sunken:#F4F5F6;
  --border:#E1E3E6; --control:#80868F;
  --text:#0C0D0E; --muted:#50565F;
  --primary:#16181B; --primary-hover:#33373C; --on-primary:#FFFFFF;
  --link:#006684; --focus:#007A9E;
  --danger:#B81D13; --danger-hover:#91160E; --on-danger:#FFFFFF; --danger-soft:#FDECEA;
  --success:#12683A; --success-soft:#E7F5EC;
  --warning:#825000; --warning-soft:#FDF2DA;
  --info:#006684; --info-soft:#E3F4F9;
  --neutral:#50565F; --neutral-soft:#F0F1F3;
  --outdated:#5B3FB5; --outdated-soft:#EFEBFC;
}

/* ===== База ===== */
*, *::before, *::after { box-sizing:border-box; }
body { margin:0; background:var(--bg); color:var(--text); font:400 14px/20px var(--font-ui); }
a { color:var(--link); text-underline-offset:3px; }
:focus-visible { outline:2px solid var(--focus); outline-offset:2px; }
.mono { font-family:var(--font-code); font-size:13px; }
.muted { color:var(--muted); font-size:13px; }

/* ===== Кнопки ===== */
.btn { display:inline-flex; align-items:center; justify-content:center; gap:8px;
  min-height:var(--h-control); padding:0 12px; border:1px solid transparent;
  border-radius:var(--r-control); background:transparent; color:var(--text);
  font:600 14px/1 var(--font-ui); text-decoration:none; cursor:pointer;
  transition:background-color .12s; }
.btn:active:not(:disabled) { transform:translateY(1px); }
.btn-primary { background:var(--primary); color:var(--on-primary); }
.btn-primary:hover:not(:disabled) { background:var(--primary-hover); }
.btn-secondary { background:var(--surface); border-color:var(--control); }
.btn-secondary:hover:not(:disabled), .btn-ghost:hover:not(:disabled) { background:var(--sunken); }
.btn-danger { color:var(--danger); border-color:var(--danger); }
.btn-danger:hover:not(:disabled) { background:var(--danger-soft); }
.btn-danger-solid { background:var(--danger); color:var(--on-danger); }
.btn-danger-solid:hover:not(:disabled) { background:var(--danger-hover); }
.btn-icon { width:var(--h-control); padding:0; }
.btn:disabled { background:var(--sunken); color:var(--muted); border-color:var(--border); cursor:not-allowed; }

/* ===== Поля ===== */
.label { display:block; margin-bottom:4px; font-weight:500; }
.input { width:100%; min-height:var(--h-control); padding:5px 10px; background:var(--surface);
  color:var(--text); border:1px solid var(--control); border-radius:var(--r-control);
  font:400 14px/20px var(--font-ui); }
.input::placeholder { color:var(--muted); }
.input:hover:not(:disabled):not(:focus-visible):not([aria-invalid="true"]) { border-color:var(--muted); }
.input:focus-visible { border-color:var(--focus); outline-offset:0; }
.input[aria-invalid="true"] { border-color:var(--danger); box-shadow:inset 0 0 0 1px var(--danger); }
.input:disabled { background:var(--sunken); color:var(--muted); border-color:var(--border); }
.field-hint { margin-top:4px; color:var(--muted); font-size:13px; }
.field-error { margin-top:4px; color:var(--danger); font-size:13px; }
.editor { min-height:420px; padding:12px; font:400 14px/1.7 var(--font-code); resize:vertical; }

@media (pointer:coarse) {
  .btn, .input { min-height:44px; }
  .btn-icon { width:44px; }
  .editor { min-height:320px; font-size:16px; }
  input.input, select.input { font-size:16px; } /* без автозума в iOS */
}

/* ===== Поверхности ===== */
.card { background:var(--surface); border:1px solid var(--border); border-radius:var(--r-card); padding:24px; }
a.card { display:block; color:inherit; text-decoration:none; }
a.card:hover { border-color:var(--control); }
.modal { width:calc(100% - 32px); max-width:480px; margin:auto; padding:24px;
  background:var(--surface); color:var(--text);
  border:1px solid var(--control); border-radius:var(--r-modal); }
.modal::backdrop { background:rgb(0 0 0 / .6); }
.modal-actions { display:flex; justify-content:flex-end; gap:8px; margin-top:24px; }
.toast { position:fixed; right:16px; bottom:16px; z-index:20; max-width:360px; padding:12px 16px;
  background:var(--sunken); border:1px solid var(--control); border-radius:var(--r-card); }

/* ===== Списки, таблицы, вкладки, меню ===== */
.row { display:flex; flex-wrap:wrap; align-items:center; justify-content:space-between;
  gap:8px 16px; padding:12px 0; border-bottom:1px solid var(--border); }
.table { width:100%; border-collapse:collapse; }
.table th { color:var(--muted); font-size:13px; font-weight:500; text-align:left; }
.table th, .table td { padding:10px 12px 10px 0; border-bottom:1px solid var(--border); }
.tabs { display:flex; gap:24px; border-bottom:1px solid var(--border); }
.tab { padding:8px 0; color:var(--muted); border-bottom:2px solid transparent;
  margin-bottom:-1px; text-decoration:none; font-weight:500; }
.tab[aria-current="page"] { color:var(--text); border-bottom-color:var(--text); }
.nav-item { display:flex; align-items:center; gap:8px; padding:6px 12px;
  border-radius:var(--r-control); color:var(--muted); text-decoration:none; }
.nav-item:hover { color:var(--text); background:var(--sunken); }
.nav-item[aria-current="page"] { color:var(--text); background:var(--sunken); font-weight:600; }
.skeleton { height:16px; background:var(--sunken); border-radius:var(--r-control); }

/* ===== Бейджи ===== */
.badge { display:inline-flex; align-items:center; gap:6px; min-height:24px; padding:0 8px;
  border:1px solid transparent; border-radius:var(--r-control);
  font-size:13px; font-weight:600; white-space:nowrap; }
.badge svg { width:14px; height:14px; flex:none; }
.status-open      { color:var(--info);     background:var(--info-soft); }
.status-approved  { color:var(--success);  background:var(--success-soft); }
.status-rejected  { color:var(--danger);   background:var(--danger-soft); }
.status-withdrawn { color:var(--neutral);  background:var(--neutral-soft); }
.status-expired   { color:var(--warning);  background:var(--warning-soft); }
.status-outdated  { color:var(--outdated); background:var(--outdated-soft); }
.vote-approve { color:var(--success); background:var(--success-soft); }
.vote-reject  { color:var(--danger);  background:var(--danger-soft); }
.vote-pending { color:var(--muted);   border:1px dashed var(--control); }
.role-reader      { color:var(--muted); border-color:var(--border); }
.role-contributor { color:var(--text);  background:var(--sunken); }
.role-maintainer  { color:var(--text);  border-color:var(--text); }

/* ===== Плашки и сравнение ===== */
.notice { padding:12px 16px; border:1px solid var(--border); border-radius:var(--r-card); }
.notice-error { background:var(--danger-soft); border-color:var(--danger); }
.notice-conflict { position:sticky; top:48px; z-index:5; background:var(--warning-soft);
  border-color:var(--warning); }
.diff { overflow-x:auto; font:400 13px/1.7 var(--font-code); white-space:pre-wrap; overflow-wrap:anywhere; }
.diff-added   { background:var(--success-soft); }
.diff-removed { background:var(--danger-soft); }

/* ===== Документ (Markdown) ===== */
.markdown { max-width:68ch; font-size:16px; line-height:1.65; overflow-wrap:break-word; }
.markdown h1, .markdown h2, .markdown h3 { line-height:1.25; font-weight:600; margin:1.8em 0 .6em; }
.markdown h1 { font-size:28px; } .markdown h2 { font-size:22px; } .markdown h3 { font-size:18px; }
.markdown > :first-child { margin-top:0; }
.markdown code { font:.88em var(--font-code); background:var(--sunken);
  padding:.1em .35em; border-radius:var(--r-control); }
.markdown pre { overflow-x:auto; padding:16px; background:var(--sunken);
  border:1px solid var(--border); border-radius:var(--r-card); line-height:1.6; }
.markdown pre code { background:none; padding:0; }
.markdown blockquote { margin:1.2em 0; padding-left:16px; border-left:3px solid var(--control); color:var(--muted); }
.markdown table { display:block; overflow-x:auto; border-collapse:collapse; }
.markdown th, .markdown td { padding:8px 12px; border:1px solid var(--border); text-align:left; }
.markdown img { max-width:100%; }
.markdown hr { border:0; border-top:1px solid var(--border); margin:2em 0; }

@media (prefers-reduced-motion:reduce) { * { transition:none !important; } }
```

---

## 7. Правила компонентов

### Кнопки

| Вариант | Класс | Когда |
|---|---|---|
| Primary | `btn btn-primary` | главное действие области |
| Secondary | `btn btn-secondary` | равноправные и вспомогательные действия |
| Ghost | `btn btn-ghost` | «Отмена», действия в шапке и строках |
| Destructive | `btn btn-danger` | начало опасного действия |
| Destructive solid | `btn btn-danger-solid` | только подтверждение опасного действия |

- В группе primary стоит правее остальных в модалках и левее в обычном потоке страницы.
- Во время запроса кнопка получает `disabled`, а текст меняется: «Отправляем…», «Сохраняем…». Ширина кнопки не должна прыгать.
- Действие без прав **скрывается**, а не отключается.
- `disabled` используется для временной невозможности. Причина должна быть видна рядом: «Напишите комментарий, чтобы отклонить».
- Переход на другую страницу это ссылка `<a>`, действие это `<button>`.

### Поля

- Подпись всегда над полем. Placeholder не заменяет подпись.
- Необязательное поле помечается словом «необязательно». Звёздочки не используются.
- Ошибка: `aria-invalid="true"`, текст под полем, связь через `aria-describedby`.
- Проверять после отправки или ухода из поля, а не на каждый символ.

### Модальные окна

Используйте нативный `<dialog>` и `showModal()`: он удерживает фокус и закрывается по Esc.

- Заголовок называет действие: «Удалить страницу?»
- Текст называет последствие: «Открытые предложения станут устаревшими».
- Кнопка подтверждения повторяет действие: «Удалить страницу», а не «ОК».
- Фокус при открытии на «Отмена». Если есть обязательное поле, то на нём.
- Модалку с введённым текстом не закрывать по клику вне окна.

Подтверждение нужно для: отклонения, отзыва, снятия голосующего, исключения участника, выхода из сообщества, отзыва приглашения, удаления страницы и сообщества.

### Toast

Только для подтверждения успеха: «Ссылка скопирована», «Предложение отозвано». Исчезает через 5 секунд, `role="status"`. Ошибки и конфликты в toast не показывать: они должны оставаться на экране.

### Markdown

- Рендерить с санитизацией, сырой HTML запрещён. Пример набора: `react-markdown`, `remark-gfm`, `rehype-sanitize`; `rehype-raw` не подключать.
- Подсветка синтаксиса в MVP не нужна.

---

## 8. Статусы, голоса, роли

Цвет всегда сопровождается иконкой и текстом.

### Статусы предложений

```ts
import { CircleDot, CircleCheck, CircleX, Undo2, TimerOff, History } from "lucide-react";

export const PROPOSAL_STATUS = {
  0: { key: "open",      label: "Открыто",   icon: CircleDot },
  1: { key: "approved",  label: "Принято",   icon: CircleCheck },
  2: { key: "rejected",  label: "Отклонено", icon: CircleX },
  3: { key: "withdrawn", label: "Отозвано",  icon: Undo2 },
  4: { key: "expired",   label: "Истекло",   icon: TimerOff },
  5: { key: "outdated",  label: "Устарело",  icon: History },
} as const;
// className={`badge status-${PROPOSAL_STATUS[status].key}`}
```

Порядок чисел выведен из доменной модели, его нужно сверить с работающим API.

В карточке закрытого предложения под заголовком объясните исход:

| Статус | Пояснение |
|---|---|
| Принято | «Все голосующие одобрили. Создана новая версия.» |
| Отклонено | «Предложение отклонено.» и комментарий отклонившего |
| Отозвано | «Автор отозвал предложение.» |
| Истекло | «Предложение закрыто без решения: вышел срок или не осталось голосующих.» |
| Устарело | «Страница изменилась или была удалена.» |

### Голоса

| Число | Решение | Класс | Иконка | Текст |
|---|---|---|---|---|
| 0 | Pending | `vote-pending` | `CircleDashed` | «Ожидает» |
| 1 | Approve | `vote-approve` | `CircleCheck` | «Одобрено» |
| 2 | Reject | `vote-reject` | `CircleX` | «Отклонено» |

Над списком голосов: «Одобрили 2 из 3». Под ним полоса из N равных сегментов высотой 4px с зазором 2px: `--success` одобрено, `--danger` отклонено, `--border` ожидает. Полоса декоративна (`aria-hidden`), смысл передаёт текст.

Комментарий к голосу показывается под именем голосующего.

### Роли

| Роль | Класс | Что видит в интерфейсе |
|---|---|---|
| Reader | `role-reader` | чтение, без кнопок изменения |
| Contributor | `role-contributor` | «Предложить правку» |
| Maintainer | `role-maintainer` | правки, голосование (если есть в списке), создание и удаление страниц, участники и приглашения |

Названия ролей остаются на английском, как в API. Владелец получает рядом с ролью иконку `Crown` и подпись «Владелец».

Права проверяйте по разрешениям (`ProposalCreate`, `MemberManage` и другим), а не по названию роли, если API их отдаёт.

---

## 9. Каркас приложения и экраны

### Каркас

```
┌──────────────────────────────────────────────────────────┐
│ DocForce    Мои сообщества   Поиск              Профиль  │ 48px
├────────────┬─────────────────────────────────────────────┤
│ Команда    │  Заголовок экрана          [Главное действие]│
│            │                                             │
│ Страницы   │  Контент                                    │
│ Участники  │                                             │
│ Приглашения│                                             │
│ Настройки  │                                             │
└────────────┴─────────────────────────────────────────────┘
   240px
```

Боковая панель есть только внутри сообщества. «Приглашения» видны при `MemberManage`, «Настройки» при `CommunityManage` или у владельца.

### Маршруты

| Экран | Маршрут |
|---|---|
| Вход, регистрация | `/login`, `/register` |
| Мои сообщества, поиск | `/communities`, `/communities/search` |
| Страницы сообщества | `/c/[communityId]` |
| Новая страница | `/c/[communityId]/new` |
| Страница | `/c/[communityId]/[slug]` |
| Редактор правки | `/c/[communityId]/[slug]/edit` |
| Предложения страницы | `/c/[communityId]/[slug]/proposals` |
| Карточка предложения | `/proposals/[proposalId]` |
| Участники, приглашения, настройки | `/c/[communityId]/members`, `/invitations`, `/settings` |
| Принятие приглашения | `/invite/[token]` |
| Профиль | `/profile` |

Служебные маршруты пересекаются со slug. При создании страницы запретите slug `new`, `members`, `invitations`, `settings`.

### 9.1. Вход и регистрация

Колонка 360px по центру, без боковой панели и карточки. Название продукта, заголовок, поля, primary на всю ширину, ссылка на второй экран.

- Поля: имя пользователя, пароль, при регистрации повтор пароля.
- Неверные данные (401): `notice notice-error` над формой, «Неверное имя или пароль».
- Имя занято (409): ошибка у поля имени.

### 9.2. Мои сообщества и поиск

- Заголовок и primary «Создать сообщество» (модалка с одним полем).
- Сетка карточек: 3 колонки, 2 на планшете, 1 на телефоне. Название и значок владельца, если это вы.
- Поиск: одно поле сверху, результаты строками. Запрос с задержкой 300 мс. Параметры именно `Search`, `Page`, `PageSize`.
- Поиск не даёт права вступить: вход в сообщество только по приглашению. Не рисуйте кнопку «Вступить».

### 9.3. Список страниц

Строки: заголовок (ссылка), под ним slug моноширинным; справа версия `v7`, кто и когда обновил. Primary «Создать страницу» при `DocumentCreate`. Поиска и сортировки в API нет, поэтому полей для них нет.

### 9.4. Просмотр страницы

```
Команда / deploy-guide
Как выкатывать релиз                 [Предложить правку] [⋯]
v7, обновил ivan 8 декабря
[Текст]  [Предложения]
──────────────────────────────
Markdown, до 68ch
```

- «Предложить правку» только при `ProposalCreate`.
- «Удалить страницу» в меню `⋯` при `DocumentDelete`.
- Вкладка «Предложения»: фильтр «Открытые» (`status=0`) и «Все» (без `status`, проверить на API). Строка: заголовок, статус, автор, срок.

### 9.5. Создание страницы и редактор правки

Две колонки на `≥ 1024px`: слева исходный Markdown, справа предпросмотр. На узких экранах вкладки «Редактор» и «Предпросмотр».

| Новая страница | Правка |
|---|---|
| заголовок | название предложения |
| slug | описание (необязательно): зачем правка |
| текст | срок голосования |
| | текст, заполненный текущей версией |
| «Создать страницу» | «Отправить на голосование» |

- Над редактором правки: «Основано на v7». `baseVersionId` берётся при открытии редактора.
- Срок голосования: выбор «3 дня», «7 дней», «14 дней», по умолчанию 7. Это предложение дизайна, клиент передаёт `expiresAt` в UTC.
- Если текст не изменён, кнопка отключена с подсказкой «Пока нет изменений».
- Черновик сохраняется в `localStorage` с ключом по пользователю и странице: текст, поля, `baseVersionId`, исходный текст базы. Удаляется после успешной отправки и при выходе из аккаунта.
- При уходе со страницы с несохранёнными изменениями предупреждать.
- Если автор единственный голосующий, предложение принимается сразу. Показать: «Принято. Создана новая версия.»

### 9.6. Карточка предложения

```
Обновить шаги отката        [◉ Открыто]
anna, на основе v7, голосование до 15 декабря
Описание автора

┌ Предлагаемый текст ─────────┐  ┌ Голоса ─────────────┐
│ Markdown                    │  │ Одобрили 1 из 3     │
│                             │  │ ▮▯▯                 │
│                             │  │ anna   ✓ Одобрено   │
│                             │  │ ivan   ◌ Ожидает    │
│                             │  │ olga   ◌ Ожидает    │
│                             │  │                     │
│                             │  │ [Одобрить]          │
│                             │  │ [Отклонить]         │
│                             │  │ Голос нельзя изменить│
└─────────────────────────────┘  └─────────────────────┘
```

Правая колонка 320px, прилипает при прокрутке. На узких экранах блок голосов стоит **после** текста: сначала прочитать, потом голосовать.

| Элемент | Условие показа |
|---|---|
| «Одобрить», «Отклонить» | статус `Open`, срок не вышел, ваш голос `Pending` |
| «Отозвать предложение» | вы автор, статус `Open` |
| «Снять голосующего» (в строке голоса) | вы владелец, статус `Open`, его голос `Pending` |

- «Отклонить» открывает модалку с обязательным комментарием. Подтверждение: «Отклонить предложение» (`btn-danger-solid`). Подсказка: «Предложение сразу закроется».
- «Одобрить» тоже окончательно. Достаточно подписи под кнопками, отдельная модалка не нужна.
- После любого действия перезапросите карточку: статус мог измениться.

### 9.7. Участники

Таблица: имя, роль, действия. Смена роли через `select` в строке, исключение через меню строки.

- У владельца нет элементов управления.
- Роль Maintainer назначает и снимает только владелец (целевое правило, проверить).
- «Покинуть сообщество» под таблицей, у владельца скрыто.
- На телефоне строки превращаются в блоки.

### 9.8. Приглашения

Primary «Создать приглашение», модалка: роль, срок (необязательно), число использований (необязательно). Maintainer в списке ролей только у владельца.

Список: роль, срок, «использовано 2 из 5», действие «Отозвать». После создания покажите ссылку моноширинным в поле только для чтения и кнопку «Скопировать».

### 9.9. Принятие приглашения

Колонка 360px: «Вас приглашают в {название}», бейдж роли, срок, primary «Вступить». Неавторизованного отправить на вход и вернуть обратно. Недействительная ссылка (404 или 410): «Приглашение больше не действует. Попросите новую ссылку.» Уже участник (409): «Вы уже в этом сообществе» и ссылка на него.

### 9.10. Профиль и настройки

- Профиль: имя пользователя, дата регистрации, тема, «Выйти».
- Настройки сообщества: переименование. Удаление в отдельном блоке внизу, только владельцу, с вводом названия для подтверждения.

### Чего не рисовать

Этого нет в текущем API: история версий, сравнение двух принятых версий, откат с выбором версии, счётчик «нужно проголосовать», редактор ролей, журнал событий, уведомления, комментарии к строкам.

---

## 10. Конфликт версии (409)

Срабатывает, только когда код ошибки `Document.BaseVersion`. Другие 409 (занят slug или имя) это обычные ошибки поля.

**Что происходит**

1. Редактор остаётся открытым. Текст, курсор и прокрутка не меняются.
2. Сверху появляется `notice notice-conflict` с иконкой `TriangleAlert` и `role="status"`.
3. Фоном запрашивается `GET /documents/{id}`.

**Текст плашки**

> **Страница изменилась, пока вы редактировали**
> Ваш черновик сохранён. Перенесите в него новые изменения перед отправкой.
>
> [Посмотреть изменения]  [Взять v8 за основу]

**Поведение**

- «Посмотреть изменения» открывает рядом с редактором сравнение исходного текста базы (v7) с текущим (v8). Для построчного сравнения подойдёт пакет `diff`. Добавленные строки: `diff-added` и знак `+`, удалённые: `diff-removed` и знак `−`.
- «Взять v8 за основу» доступна после просмотра изменений. Она меняет только `baseVersionId` и исходный текст базы. Черновик не трогает.
- Повторная отправка выполняется отдельным нажатием «Отправить на голосование».

> **Важно.** Предложение содержит полный текст страницы, а не патч. Если сменить базу и не перенести чужие изменения вручную, принятие предложения их затрёт. Поэтому перенос нельзя делать одной кнопкой без просмотра.

Красный цвет, модальное окно, перезагрузка и автоматическая замена текста здесь не используются.

---

## 11. Загрузка, пустые состояния, ошибки

### Загрузка

Для списков и документа `skeleton` по форме будущего контента, без мерцания. Для действий состояние на самой кнопке. Полноэкранный спиннер не использовать.

### Пустые состояния

Текст по центру области и действие, если у пользователя есть право. Без иллюстраций.

| Где | Текст | Действие |
|---|---|---|
| Нет сообществ | «Вы пока не состоите в сообществах» | «Создать сообщество» |
| Нет страниц | «Здесь пока нет страниц» | «Создать страницу» |
| Нет открытых предложений | «Открытых предложений нет» | «Предложить правку» |
| Поиск без результата | «Ничего не найдено» | |
| Нет приглашений | «Приглашений пока нет» | «Создать приглашение» |

### Ошибки

| Код | Что показать |
|---|---|
| 400, 422 | ошибки у полей; общую, если поле неизвестно, над формой |
| 401 | один раз обновить токен; при неудаче вход, черновик сохранить |
| 403 | «У вас нет прав на это действие», перезапросить данные о роли |
| 404 | «Страница не найдена или у вас нет к ней доступа» |
| 409 | по коду ошибки, см. раздел 10 |
| 5xx, нет сети | `notice-error` и кнопка «Повторить», форму не очищать |

Формы ответов API не описаны в OpenAPI, коды нужно проверить на запущенном сервере.

Пагинация: «Назад», «2 из 5», «Вперёд». Скрыта, если страница одна.

---

## 12. Тексты интерфейса

- Обращение на «вы». Короткие предложения, без извинений и восклицаний.
- Кнопка называет действие: «Создать страницу», а не «Отправить».
- Одно действие называется одинаково в кнопке, заголовке модалки и toast.
- Ошибка говорит, что случилось и что сделать.
- Даты: «8 декабря», для прошлых лет с годом. Хранятся в UTC, показываются в часовом поясе пользователя. Точное время в `title` и `<time dateTime>`.

---

## 13. Доступность

Контраст рассчитан по WCAG 2.x.

| Пара | Нужно | Тёмная | Светлая |
|---|---|---|---|
| text на surface | 4.5 | 16.3 | 19.5 |
| muted на bg | 4.5 | 8.8 | 7.4 |
| текст primary-кнопки | 4.5 | 17.5 | 17.8 |
| link на surface | 4.5 | 9.7 | 6.5 |
| danger на surface | 4.5 | 7.9 | 6.5 |
| бейджи статусов, минимум | 4.5 | 7.1 | 5.7 |
| control на surface | 3.0 | 3.8 | 3.7 |
| focus на bg | 3.0 | 10.4 | 4.9 |

`--border` даёт около 1.3:1, поэтому не используется как единственный признак элемента управления.

Обязательно:

- всё управляется с клавиатуры, фокус виден;
- один `h1` на экране; в Markdown заголовки документа начинаются под ним (понизьте уровни при рендере, сохранив размеры);
- у активного пункта меню и вкладки `aria-current="page"`;
- смысл не передаётся только цветом;
- на сенсорных экранах цели не меньше 44px;
- страница не прокручивается горизонтально, широкие таблицы и код прокручиваются внутри себя.

---

## 14. Чек-лист приёмки

- [ ] Все экраны проверены в тёмной и светлой темах
- [ ] В компонентах нет HEX-значений, только токены
- [ ] Нет теней, градиентов и pill-форм
- [ ] На каждой области не больше одной primary-кнопки
- [ ] Все шесть статусов имеют цвет, иконку и текст
- [ ] Reader не видит кнопок изменения
- [ ] Отклонить без комментария нельзя
- [ ] Кнопки голосования исчезают после голоса и закрытия
- [ ] При 409 `Document.BaseVersion` черновик остаётся на месте
- [ ] Черновик переживает перезагрузку страницы и повторный вход
- [ ] Проверены ширины 360, 768 и 1440px
- [ ] Основные сценарии пройдены только клавиатурой
