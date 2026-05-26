# Интерактивная система управления производством

Веб-приложение на **ASP.NET Core 8 MVC** с **Entity Framework Core** и **SQLite** для планирования заказов, управления производственными линиями и учёта материалов.

## Требования

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

Проверка установки:

```powershell
dotnet --version
```

## Быстрый запуск

1. Перейдите в папку проекта:

```powershell
cd c:\Users\User\source\repos\ProductionManagementSystem
```

2. Восстановите зависимости и соберите проект:

```powershell
dotnet restore
dotnet build
```

3. Запустите приложение:

```powershell
dotnet run
```

4. Откройте в браузере:

**http://localhost:5180**

При первом запуске автоматически создаётся база `Data/production.db` и загружаются демонстрационные данные (материалы, продукты, линии, заказы).

## Разделы интерфейса

| Раздел | Назначение |
|--------|------------|
| **Материалы** | Склад, низкий запас, пополнение |
| **Продукты** | Каталог, BOM (состав материалов) |
| **Заказы** | Создание и запуск заказов (линия обязательна) |
| **Линии** | Статус, эффективность, расписание, запуск заказов в ожидании |

## REST API (примеры)

Базовый URL: `http://localhost:5180`

| Метод | URL |
|-------|-----|
| GET | `/api/materials?low_stock=true` |
| POST | `/api/materials` |
| GET | `/api/products?category=Корпуса` |
| POST | `/api/products` |
| GET | `/api/lines?available=true` |
| GET | `/api/orders?status=active&date=today` |
| POST | `/api/orders` |
| POST | `/api/calculate/production` |

## Формула времени производства

```
Время (мин) = (Количество × ВремяНаЕдиницу) / КоэффЭффективности
```

Коэффициент эффективности линии: **от 0,5 до 2,0** (1,0 — нормальная скорость).

## Устранение неполадок

**Порт занят** — измените порт в `Properties/launchSettings.json` или остановите другой процесс на `5180`.

**Ошибка схемы БД** — остановите приложение, удалите `Data/production.db` и запустите снова.

**Файл БД заблокирован** — закройте все запущенные экземпляры `dotnet run` / отладку в IDE.

## Структура проекта

```
ProductionManagementSystem/
├── Controllers/       # MVC и API
├── Data/              # DbContext, миграции схемы, seed
├── Models/            # Сущности EF Core
├── Services/          # Бизнес-логика
├── Views/             # Razor-страницы
├── wwwroot/           # CSS, JS
└── Program.cs
```
