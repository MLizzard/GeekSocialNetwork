# Fandom Social Network API

Социальная сеть для фандомов, построенная на ASP.NET Core Web API.

## Возможности

- 🔐 Аутентификация и авторизация с JWT токенами
- 👥 Управление пользователями и профилями
- 🏘️ Создание и управление сообществами (фандомами)
- 📝 Система постов и комментариев
- ❤️ Лайки и реакции
- 🔔 Система уведомлений
- 🔍 Поиск и фильтрация контента

## Технологии

- **Backend**: ASP.NET Core 8.0 Web API
- **Database**: PostgreSQL
- **ORM**: Entity Framework Core
- **Authentication**: JWT Bearer Tokens
- **Real-time**: SignalR
- **Documentation**: Swagger/OpenAPI

## Требования

- .NET 8.0 SDK
- PostgreSQL 12+
- Visual Studio 2022 или VS Code

## Установка и запуск

### 1. Клонирование репозитория

```bash
git clone <repository-url>
cd FandomSocialNetwork
```

### 2. Настройка базы данных

Убедитесь, что PostgreSQL запущен и создайте базу данных:

```sql
CREATE DATABASE FandomSocialNetwork;
```

### 3. Настройка строки подключения

Отредактируйте файл `src/FandomSocialNetwork.API/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=FandomSocialNetwork;Username=your_username;Password=your_password"
  }
}
```

### 4. Установка зависимостей

```bash
cd src/FandomSocialNetwork.API
dotnet restore
```

### 5. Применение миграций

```bash
dotnet ef database update
```

### 6. Запуск приложения

```bash
dotnet run
```

Приложение будет доступно по адресу: `https://localhost:7000`

## API Документация

После запуска приложения, документация Swagger будет доступна по адресу:
- `https://localhost:7000/swagger`

## Структура проекта

```
src/FandomSocialNetwork.API/
├── Controllers/          # API контроллеры
├── Data/                # Контекст базы данных
├── Models/              # Модели данных
├── Services/            # Бизнес-логика
├── Program.cs           # Точка входа
└── appsettings.json     # Конфигурация
```

## Основные модели

- **ApplicationUser** - Пользователи системы
- **Community** - Сообщества/фандомы
- **Post** - Посты пользователей
- **Comment** - Комментарии к постам
- **Like** - Лайки постов
- **Follow** - Подписки между пользователями
- **Notification** - Уведомления
- **CommunityMember** - Участники сообществ

## API Endpoints

### Аутентификация
- `POST /api/auth/register` - Регистрация
- `POST /api/auth/login` - Вход
- `POST /api/auth/refresh` - Обновление токена
- `POST /api/auth/logout` - Выход

### Сообщества
- `GET /api/communities` - Список сообществ
- `GET /api/communities/{id}` - Получить сообщество
- `POST /api/communities` - Создать сообщество
- `PUT /api/communities/{id}` - Обновить сообщество
- `DELETE /api/communities/{id}` - Удалить сообщество

### Посты
- `GET /api/posts/{id}` - Получить пост
- `GET /api/posts/community/{communityId}` - Посты сообщества
- `GET /api/posts/feed` - Лента пользователя
- `POST /api/posts` - Создать пост
- `PUT /api/posts/{id}` - Обновить пост
- `DELETE /api/posts/{id}` - Удалить пост

## Разработка

### Добавление новых миграций

```bash
dotnet ef migrations add MigrationName
```

### Применение миграций

```bash
dotnet ef database update
```

### Откат миграций

```bash
dotnet ef database update PreviousMigrationName
```

## Лицензия

MIT License

