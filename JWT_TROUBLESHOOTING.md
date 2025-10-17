# Решение проблем с JWT токенами

## Как правильно использовать токен в Postman

### 1. Регистрация/Вход
```
POST https://localhost:7000/api/auth/register
Content-Type: application/json

{
  "email": "test@example.com",
  "password": "Password123",
  "displayName": "Test User"
}
```

**Ответ:**
```json
{
  "success": true,
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "...",
  "userId": "...",
  "displayName": "Test User",
  "email": "test@example.com"
}
```

### 2. Использование токена в Postman

**ВАЖНО:** Токен должен быть в заголовке `Authorization` в формате:
```
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

**В Postman:**
1. Перейдите на вкладку **Authorization**
2. Выберите тип: **Bearer Token**
3. Вставьте токен в поле **Token** (БЕЗ слова "Bearer" - оно добавляется автоматически)

**ИЛИ:**

1. Перейдите на вкладку **Headers**
2. Добавьте заголовок:
   - Key: `Authorization`
   - Value: `Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...` (с пробелом после Bearer!)

### 3. Тестирование токена

Используйте тестовый эндпоинт:
```
GET https://localhost:7000/api/test/test-auth
Authorization: Bearer {ваш_токен}
```

Этот эндпоинт покажет все claims из токена и подтвердит, что аутентификация работает.

### 4. Частые проблемы

#### Проблема: 401 Unauthorized

**Возможные причины:**

1. **Токен не передается правильно**
   - Убедитесь, что используется формат: `Bearer {token}`
   - Проверьте, что нет лишних пробелов
   - Убедитесь, что токен скопирован полностью

2. **Токен истек**
   - Токены действительны 7 дней (по умолчанию)
   - Зарегистрируйтесь или войдите снова для получения нового токена

3. **Неверный Issuer/Audience**
   - Проверьте `appsettings.json`:
     - Issuer: "FandomSocialNetwork"
     - Audience: "FandomSocialNetworkUsers"
   - Эти значения должны совпадать при генерации и валидации

4. **Неверный ключ**
   - Ключ в `appsettings.json` должен быть одинаковым
   - Минимальная длина: 32 символа

5. **HTTPS vs HTTP**
   - Если используете HTTPS, убедитесь, что URL правильный
   - Проверьте сертификат в Postman (Settings → SSL certificate verification)

### 5. Проверка логов

Приложение теперь логирует детальную информацию об ошибках аутентификации:
- Проверьте консоль/логи приложения
- Ищите сообщения типа "Authentication failed" или "Token validated successfully"

### 6. Проверка конфигурации

Убедитесь, что в `appsettings.json`:
```json
{
  "Jwt": {
    "Key": "YourSuperSecretKeyThatIsAtLeast32CharactersLong!",
    "Issuer": "FandomSocialNetwork",
    "Audience": "FandomSocialNetworkUsers",
    "ExpiryInDays": 7
  }
}
```

### 7. Примеры запросов

**Успешный запрос:**
```
GET https://localhost:7000/api/users/me
Headers:
  Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIiwibmFtZSI6IkpvaG4gRG9lIiwiaWF0IjoxNTE2MjM5MDIyfQ.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c
```

**Неправильный формат (НЕ РАБОТАЕТ):**
```
Authorization: eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...  ❌ (без Bearer)
Authorization: bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...  ❌ (маленькие буквы)
Authorization: Bearer  eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...  ❌ (двойной пробел)
```

**Правильный формат:**
```
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...  ✅
```


