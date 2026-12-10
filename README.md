лабораторная работа №7

WPF-приложение на C# / .NET 8 для MySQL-базы `farm_enterprise`.
25 таблиц, роли, CRUD, поиск, сортировка, документы, экспорт CSV/Excel,
справка, настройки и переключение языка RU / 中文.

## Быстрый запуск

1. Выполнить `setup_database.bat` и ввести пароль root MySQL.
   Скрипт создаст таблицы `app_role`, `app_user`, `app_menu`, `app_right`
   и пользователя `farm_app`.
2. Запустить:

```powershell
dotnet run --project src/FarmApp/FarmApp.csproj
```

Если MySQL работает не на порту `3306`, изменить `Port` в
`src/FarmApp/appsettings.json`.

## Учётные записи

| Логин | Пароль | Роль |
|---|---|---|
| `owner` | `Owner_2026!` | Владелец |
| `agro` | `Agro_2026!` | Агроном |
| `engineer` | `Engineer_2026!` | Инженер |
| `reader` | `Reader_2026!` | Наблюдатель |

## Структура

```text
FarmApp.sln
src/
  FarmApp.Core/        — БД, авторизация, схема, CRUD
  FarmApp.Modules/     — WPF-страницы и диалоги
  FarmApp/             — вход, главное окно, меню
db/                    — SQL-скрипты
setup_database.bat
```

Исходный код содержит подробные комментарии на китайском языке.
