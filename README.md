# character laiu — анкета персонажа

Локальное приложение для писателей: анкеты героев, настраиваемые разделы и поля,
граф связей, печать, импорт и экспорт. Работает целиком в браузере на
**.NET 10 / Blazor WebAssembly** — без сервера, регистрации, аналитики и отправки
анкет во внешние сервисы.

## Возможности

- Несколько героев с категориями, копированием и автосохранением в `localStorage`.
- Редактируемая схема анкеты: разделы, поля, парные колонки, подсказки и иконки.
- Интерактивный canvas-граф одно- и двусторонних связей.
- Экспорт в Markdown/JSON, обратный импорт JSON и чистая печатная версия.
- Светлая/тёмная темы и адаптивная вёрстка.

## Устройство

```text
src/Charlaiu.Web/
├── Domain/       модели анкеты и связей
├── Services/     localStorage, импорт/экспорт и браузерные операции
├── Pages/        интерфейс редактора
└── wwwroot/      стили, CSP и canvas-граф
tests/Charlaiu.UnitTests/
```

Домен не зависит от браузера. Хранилища скрыты за интерфейсами, экспортёры — за
единым контрактом. Версии пакетов централизованы в `Directory.Packages.props`,
общие строгие настройки — в `Directory.Build.props`, стабильный SDK закреплён в
`global.json`.

Производительность и надёжность:

- анкеты хранятся по отдельным ключам; автосохранение сериализует только текущую
  анкету и использует кеш индекса;
- стартовые чтения независимых данных запускаются параллельно, сами анкеты
  загружаются одним пакетным JS-вызовом;
- `System.Text.Json` использует сгенерированные сериализаторы;
- граф считается вне Blazor и полностью останавливает `requestAnimationFrame`,
  когда физика и анимации успокоились;
- импорт и экспорт обрабатываются потоково; импорт ограничен 5 МБ, 128 разделами
  и 2048 полями, повреждённые данные не заменяют существующие анкеты;
- Release-публикация триммится, ICU-данные исключены через invariant globalization.

## Безопасность и границы

- Пользовательский текст выводится через экранирующие биндинги Blazor.
- Meta CSP разрешает код и ресурсы только с текущего origin; для production-хоста
  дополнительно нужен HTTP-заголовок `Content-Security-Policy` с
  `frame-ancestors 'none'` (эта директива не работает в `<meta>`), а для HTTPS — HSTS.
- `localStorage` не шифруется: любой скрипт с тем же origin имеет к нему доступ.
  Для чувствительных анкет нужен отдельный доверенный origin и защищённый профиль браузера.
- Проверка NuGet охватывает прямые и транзитивные advisories. Найденные лицензии —
  только MIT и Apache-2.0; подробности в [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## Разработка

Нужен стабильный .NET SDK `10.0.405` или совместимый patch той же feature band.

```bash
dotnet restore
dotnet run --project src/Charlaiu.Web
dotnet test -c Release
dotnet publish src/Charlaiu.Web -c Release
```

Проверка зависимостей:

```bash
dotnet package list --project Charlaiu.slnx --outdated --include-transitive
dotnet package list --project Charlaiu.slnx --vulnerable --include-transitive
dotnet package list --project Charlaiu.slnx --deprecated --include-transitive
pwsh -File eng/Check-NuGetLicenses.ps1
```
