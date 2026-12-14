# Запросы к backend

Расхождения контракта API с ожиданиями фронта. Шаблон записи:
эндпоинт, что сейчас, что ожидается, что исправить на backend, временный обход на фронте.

## BE-01: versions-эндпоинты отсутствуют в OpenAPI

- **Эндпоинты:** `GET /api/v1/documents/{documentId}/versions`, `GET /api/v1/documents/{documentId}/versions/{version}`
- **Сейчас:** в `v1.json` путей нет. Живой backend эндпоинты отдаёт, формы ответов совпадают с контрактом из задания на таймлайн (`currentVersionId`, `items[]` без текста; detail с `content`, `proposal`, `isCurrent`), 404 на отсутствующую версию — `VersionDocument.NotFound`.
- **Ожидается:** эндпоинты описаны в OpenAPI с теми же схемами.
- **Что исправить на backend:** добавить пути и схемы `VersionListResponse` / `VersionDetail` в спецификацию (поведение уже верное, менять код не нужно).
- **Временный обход:** нет, фронт работает с живыми ответами.

## BE-02: создание proposal падает на FK ProposalVotes → Users

- **Статус:** исправлено полностью (проверено 2026-12-14: обычный proposal создаётся и авто-принимается sole-voter'ом; rollback также проходит и создаёт новую версию).
- **Эндпоинт:** `POST /api/v1/documents/{documentId}/proposals`, `POST /api/v1/documents/{documentId}/rollback`
- **Сейчас:** создание обычного proposal починено (создаётся, sole-voter автоматически принимает, появляется v2). Создание proposal через rollback по-прежнему `500` — `23503: INSERT или UPDATE в таблице "ProposalVotes" нарушает FK_ProposalVotes_Users_UserId`. Похоже, rollback-путь собирает снимок голосующих отдельно и также пишет не те id.
- **Ожидается:** оба пути создают proposal со строками `ProposalVote`, ссылающимися на реальных пользователей.
- **Что исправить на backend:** в rollback-хендлере писать `ProposalVote.UserId = member.UserId` (как в обычном create proposal), не `member.Id`.
- **Временный обход:** успешный откат сквозняком не проверить, фронт не костылит — кнопка отката корректно показывает ошибку модалки при 500.

## BE-04: GET versions/{version} возвращает не ту версию; форма proposal в списке не по контракту

- **Статус:** исправлено (проверено 2026-12-14: `versions/2` отдаёт v2 с её контентом; в списке и detail `proposal.id` присутствует, плюс безвредное поле `closedAt`; `title` у proposal в detail нет — фронт показывает просто «Предложение»).
- **Эндпоинты:** `GET /api/v1/documents/{documentId}/versions/{version}`, `GET /api/v1/documents/{documentId}/versions`
- **Сейчас:** было: `GET .../versions/2` возвращал содержимое v1; `proposal` приходил как `{ proposalId, description, closedAt }`.
- **Ожидается:** detail отдаёт запрошенную версию; `proposal.id` в списке и detail.
- **Что исправить на backend:** фильтровать detail-запрос по номеру версии; унифицировать имя поля в `id` (или поправить контракт на `proposalId`, тогда фронт оставит как есть).
- **Временный обход:** не требуется; фронт принимает оба имени (`id ?? proposalId`).

## BE-03: rollback не возвращает id созданного proposal

- **Статус:** исправлено (проверено 2026-12-14: успешный rollback возвращает `200` с телом — голый JSON-string GUID созданного proposal, например `"01a274c6-…"`. Фронт это разбирает; воркараунд на `/home` остался только как запасной путь, если id не пришёл).
- **Эндпоинт:** `POST /api/v1/documents/{documentId}/rollback`
- **Сейчас:** было — успешный ответ `NoContentResult {"statusCode":200}` без идентификатора.
- **Ожидается:** `200/201` с `proposalId` созданного предложения, чтобы фронт мог перейти на `/proposals/{id}`.
- **Что исправить на backend:** возвращать id созданного proposal (или весь `ProposalDetailDTO`). Сейчас тело — голая строка GUID; объект `{ proposalId }` был бы удобнее.
- **Временный обход:** `// WORKAROUND(BE-03)` в `components/documents/document-page.tsx` — если id не извлёкся из ответа, инвалидируем список версий и уводим на `/home`.
- **Замечание:** `POST /api/v1/documents/{documentId}/proposals` при этом по-прежнему отвечает `204` без id — для будущих страниц создания proposal понадобится аналогичный возврат id.
