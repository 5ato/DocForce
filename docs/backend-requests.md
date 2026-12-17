# Запросы к backend

Расхождения контракта API с ожиданиями фронта. Шаблон записи:
эндпоинт, что сейчас, что ожидается, что исправить на backend, временный обход на фронте.

## BE-01: versions-эндпоинты отсутствуют в OpenAPI

- **Статус:** исправлено (проверено 2026-12-17: пути и схемы `VersionTimelineDTO` / `VersionDetailDTO` описаны в `v1.json`).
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

- **Статус:** исправлено (проверено 2026-12-17: `proposal` в списке и detail — `ProposalRefDTO {id, title, description}`; в detail добавлен `previousVersion`).
- **Эндпоинты:** `GET /api/v1/documents/{documentId}/versions/{version}`, `GET /api/v1/documents/{documentId}/versions`
- **Сейчас:** было: `GET .../versions/2` возвращал содержимое v1; `proposal` приходил как `{ proposalId, description, closedAt }`.
- **Ожидается:** detail отдаёт запрошенную версию; `proposal.id` в списке и detail.
- **Что исправить на backend:** фильтровать detail-запрос по номеру версии; унифицировать имя поля в `id` (или поправить контракт на `proposalId`, тогда фронт оставит как есть).
- **Временный обход:** не требуется; фронт читает `proposal.id` и `proposal.title`.

## BE-05: GET /documents/{id} и GET /documents/{id}/proposals отдают 403 владельцу

- **Статус:** исправлено (проверено 2026-12-17: оба эндпоинта отдают `200` владельцу/Maintainer'у).
- **Эндпоинты:** `GET /api/v1/documents/{documentId}`, `GET /api/v1/documents/{documentId}/proposals`
- **Сейчас:** было — `403` владельцу и Maintainer'у сообщества.
- **Ожидается:** активный участник сообщества читает документ и список его предложений (как минимум с `document.read`); постороннему — 404.
- **Что исправить на backend:** проверка доступа в read-хендлерах по id документа.
- **Временный обход:** не требуется; на странице предложений 403 обрабатывается нейтральной плашкой «нет доступа».

## BE-03: rollback не возвращает id созданного proposal

- **Статус:** исправлено (проверено 2026-12-14: успешный rollback возвращает `200` с телом — голый JSON-string GUID созданного proposal, например `"01a274c6-…"`. Фронт это разбирает; воркараунд на `/home` остался только как запасной путь, если id не пришёл).
- **Эндпоинт:** `POST /api/v1/documents/{documentId}/rollback`
- **Сейчас:** было — успешный ответ `NoContentResult {"statusCode":200}` без идентификатора.
- **Ожидается:** `200/201` с `proposalId` созданного предложения, чтобы фронт мог перейти на `/proposals/{id}`.
- **Что исправить на backend:** возвращать id созданного proposal (или весь `ProposalDetailDTO`). Сейчас тело — голая строка GUID; объект `{ proposalId }` был бы удобнее.
- **Временный обход:** `// WORKAROUND(BE-03)` в `components/documents/document-page.tsx` — если id не извлёкся из ответа, инвалидируем список версий и уводим на `/home`.
- **Замечание:** `POST /api/v1/documents/{documentId}/proposals` при этом по-прежнему отвечает `204` без id — фронт ищет созданное предложение через `GET /users/me/proposals` (`// WORKAROUND(BE-03)` в `proposal-edit-page.tsx`).

## BE-11: снятие голосующего всегда падает с 404 Document.NotFound

- **Статус:** исправлено (проверено 2026-12-17 через фронтовый прокси: владелец снял Pending-голосующего, предложение единогласно принято оставшимся голосом автора, создана `resultingVersion`; фронт изменений не потребовал).
- **Эндпоинт:** `DELETE /api/v1/proposals/{proposalId}/voters/{voterId}`
- **Сейчас:** владелец сообщества со снятым Pending-голосующим получает `404 {"title":"Document.NotFound"}` (проверено 2026-12-17 прямым запросом и через фронтовый прокси). Причина в коде: `RemoveVoterCommandHandler` ищет документ по `proposal.Id` вместо `proposal.DocumentId` (`src/DocForce.Application/Features/Proposals/Commands/RemoveVoterCommandHandler.cs:49`), поэтому документ не находится никогда. В `CastVoteCommandHandler` тот же вызов сделан правильно.
- **Ожидается:** `200` и голосующий снят; если остальные голоса — одобрения, предложение принимается и создаётся новая версия (доменная логика `Proposal.RemoveVoter` / `CloseIfUnanimous` это уже умеет); посторонним — 403, уже проголосовавшим — ошибка домена.
- **Что исправить на backend:** в `RemoveVoterCommandHandler` заменить `GetDocumentById(proposal.Id)` на `GetDocumentById(proposal.DocumentId)`.
- **Временный обход:** фронт показывает кнопку по `permissions.canRemoveVoters` и Pending-статусу, ошибку 404 — в подтверждающем диалоге («Не удалось найти документ предложения»); после фикса заработает без изменений фронта.

## BE-16: POST invitations в спеке — NoContent, живой ответ — токен

- **Статус:** исправлено в коде (`ProducesResponseType<InvitationTokenResponse>` в `CommunityController`; живой ответ подтверждён 2026-12-17 — `200 {"token":...}`), но `v1.json` на фронте ещё не перегенерирован — там по-прежнему `NoContentResult`.
- **Эндпоинт:** `POST /api/v1/communities/{communityId}/invitations`
- **Сейчас:** в `v1.json` успешный ответ описан как `200 NoContentResult {"statusCode":200}`, но живой backend возвращает `200 {"token":"..."}` (проверено 2026-12-17). Фронт зависит ровно от этого: сразу после создания показывает ссылку `https://<host>/invite/{token}`.
- **Ожидается:** в спеке `200 InvitationTokenResponse { token }` (как у `GET /invitations/{invitationId}`).
- **Что исправить на backend:** поправить `ProducesResponseType` / перегенерировать `v1.json`; поведение менять не нужно.
- **Временный обход:** нет; фронт читает `token` из ответа, а если его не окажется — находит newest в списке и запрашивает токен по id.

## BE-17: accept приглашения — ожидались 410/409, backend отдаёт 400

- **Статус:** исправлено и проверено вживую 2026-12-17: истёкшая ссылка на accept — `410 Invitation.Expired`, уже участник — `409 Community.Members.Already` (фабрика `Invitation.AlreadyMember` в коде есть, но живой путь идёт через прежний код с исправленным статусом). Отозванная/исчерпанная ссылка по-прежнему `400 Invitation.NotValid` — фронт и её показывает как «недействительна или истекла» по коду ошибки. На preview истёкшее/отозванное — `404 Invitation.NotFound`.
- **Эндпоинт:** `POST /api/v1/invitations/{token}/accept`, `GET /api/v1/invitations/{token}`
- **Сейчас:** истёкшее/отозванное/исчерпанное приглашение на accept — `400 {"title":"Invitation.NotValid"}` (тип ошибки BadRequest), уже участник — `400 {"title":"Community.Members.Already"}` (тоже BadRequest). На preview истёкшее/отозванное выглядит как `404 Invitation.NotFound`, битый токен — `400 Invitation.Token`.
- **Ожидается:** недействительно/истекло — `410 Gone`, уже участник — `409 Conflict` (контроллер и объявляет `ProducesResponseType 409`, но доменные ошибки имеют тип BadRequest и мапятся в 400).
- **Что исправить на backend:** дать ошибкам `Invitation.NotValid` тип Gone (410), а `Community.Members.Already` — Conflict (409), либо поправить контракт в `v1.json`.
- **Временный обход:** фронт на странице `/invite/[token]` различает случаи по коду `title`: NotValid/NotFound/Token → «ссылка недействительна или истекла», Members.Already или 409 → «вы уже участник» с кнопкой в сообщество.

## BE-18: GET /me/pending-votes/count отсутствует на backend

- **Эндпоинт:** `GET /api/v1/users/me/pending-votes/count` (ожидается фронтом)
- **Сейчас:** маршрута нет ни в контроллере, ни в `v1.json`; DTO `PendingVoteCountDTO { count }` в коде существует, но не используется. Прямой запрос отдаёт 404 (проверено 2026-12-17 — маршрут не матчится).
- **Ожидается:** `200 { "count": N }`, где N совпадает с `totalCount` списка `GET /me/pending-votes` без фильтра сообщества.
- **Что исправить на backend:** добавить роут `me/pending-votes/count` (тот же запрос, только Count) и описать в спеке.
- **Временный обход:** хук `usePendingVotesCount` на фронте сначала пробует `/count`, при отсутствии берёт `totalCount` списка с `pageSize=1` (ключ кэша тот же — `['me','pending-votes','count']`); после появления эндпоинта fallback не сработает сам.
