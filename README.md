# GMWOG Market — практическая работа №4

Мини-маркетплейс из трёх частей: **БД (3НФ) → REST API (ASP.NET Core) → WPF-клиент (MVVM)**.
WPF не обращается к БД напрямую, все данные и все правила идут через API.

## Запуск

Нужны: .NET 8 SDK, Windows (для WPF), Visual Studio 2022 или `dotnet` CLI.

1. Запустить API (создаст `marketplace.db` и заполнит тестовыми данными):
   ```
   cd Marketplace.Api
   dotnet run
   ```
   Swagger откроется на http://localhost:5080/swagger
2. Запустить клиент (при запущенном API):
   ```
   cd Marketplace.Wpf
   dotnet run
   ```
   В Visual Studio: *Solution → Configure Startup Projects → Multiple startup projects*, оба проекта в `Start`.

| Роль | Логин | Пароль |
|---|---|---|
| Администратор | `admin` | `admin123` |
| Пользователь | зарегистрируйтесь в приложении | |

Если меняете сущности в `Models` — удалите файл `marketplace.db`: БД создаётся через `EnsureCreated` один раз (для настоящих миграций добавьте пакет `Microsoft.EntityFrameworkCore.Design` и используйте `dotnet ef migrations`).

Адрес API для клиента — константа `BaseUrl` в `Marketplace.Wpf/Infrastructure/ApiClient.cs`.
Для SQL Server/PostgreSQL замените провайдер в `Program.cs` и строку подключения, и уберите `HasConversion<double>()` в `AppDbContext`.

## Схема БД (3НФ)

```mermaid
erDiagram
    Roles ||--o{ Users : has
    Users ||--o| Carts : owns
    Carts ||--o{ CartItems : contains
    Products ||--o{ CartItems : in
    Users ||--o{ Favorites : likes
    Products ||--o{ Favorites : in
    Categories ||--o{ Products : groups
    Products ||--o{ Reviews : gets
    Users ||--o{ Reviews : writes
    Users ||--o{ Orders : places
    OrderStatuses ||--o{ Orders : status
    PickupPoints |o--o{ Orders : pickup
    Orders ||--o{ OrderItems : contains
    Products ||--o{ OrderItems : sold
```

Ключевые решения:
- Пароль хранится как PBKDF2-хеш с солью (`Services/PasswordHasher.cs`), в открытом виде нигде.
- `OrderItems.PriceAtPurchase` — цена на момент покупки; смена цены в `Products` старые заказы не трогает.
- Рейтинг товара **не хранится**, а считается как среднее по `Reviews` (`ProductMapping`).
- Состав заказа лежит в `OrderItems`, а не в колонках `Product1, Product2...`.
- Картинки: в БД только имя файла, сами файлы в `Marketplace.Api/wwwroot/images`.
- ПВЗ, статусы, роли, категории — отдельные таблицы.
- «Гость» — это запрос без токена, отдельной записи в БД у него нет.

## Где реализованы требования задания

| Требование | Где |
|---|---|
| Регистрация: логин, пароль, повтор пароля | `AuthController.Register`, `AuthViewModel` |
| Гость смотрит каталог, ищет, фильтрует, читает отзывы | `ProductsController` и `ReviewsController` без `[Authorize]` |
| Поиск по названию, фильтр по категории и цене | `ProductsController.GetAll`, `CatalogViewModel` |
| Нельзя купить при остатке 0 или отключённом товаре | `CartService.AddAsync`, `OrderService.CreateAsync` |
| Нельзя положить в корзину больше остатка | `CartService.AddAsync/SetQuantityAsync` |
| Правило 600 ₽ (доставка/ПВЗ) | `OrderService.DeliveryMinTotal`, проверка на **сервере** |
| Адрес для доставки, ПВЗ из БД | `OrderService.CreateAsync`, `PickupPointsController` |
| Списание остатка после покупки | `OrderService.CreateAsync` (в транзакции) |
| «Купить сейчас» и оформление корзины | `OrdersController.BuyNow` / `FromCart` |
| История заказов + сортировка | `OrdersController.GetMine?sort=newest\|oldest` |
| Чужие заказы недоступны | `OrderService.GetAsync` |
| Избранное без дублей, перенос в корзину | `FavoritesController` (уникальный индекс + проверка) |
| Отзывы 1–5, только авторизованные, средний рейтинг | `ReviewsController`, `ProductMapping` |
| Админ: товары, категории, ПВЗ, заказы, статусы, удаление отзывов | `[Authorize(Roles = "Admin")]` в контроллерах, `AdminViewModel` |

Бонусы: при отмене заказа товар возвращается на склад; `Stock` — concurrency token, чтобы два покупателя не купили один последний товар.

## API (кратко)

`POST /api/auth/register`, `POST /api/auth/login` ·
`GET /api/categories` · `GET /api/products?search=&categoryId=&minPrice=&maxPrice=`, `GET /api/products/{id}` ·
`GET|POST /api/products/{id}/reviews`, `DELETE /api/reviews/{id}` (admin) ·
`GET /api/cart`, `POST /api/cart/items`, `PUT|DELETE /api/cart/items/{productId}` ·
`GET /api/favorites`, `POST|DELETE /api/favorites/{productId}`, `POST /api/favorites/{productId}/to-cart` ·
`GET /api/pickup-points` ·
`POST /api/orders/from-cart`, `POST /api/orders/buy-now`, `GET /api/orders?sort=`, `GET /api/orders/{id}` ·
admin: `POST|PUT /api/products`, `POST|PUT|DELETE /api/categories`, `GET /api/pickup-points/all`, `POST|PUT|DELETE /api/pickup-points`, `GET /api/admin/orders`, `PUT /api/admin/orders/{id}/status`, `GET /api/admin/order-statuses`.

Ошибки всегда приходят как `{ "message": "..." }`.

## Как поделить работу на двоих

| Студент 1 (бэкенд) | Студент 2 (клиент) |
|---|---|
| `Models`, `Data` (БД, сид) | `Infrastructure` (`ApiClient`, команды, `Session`) |
| `Services` (хеш, JWT, корзина, заказы) | `ViewModels`: каталог, товар, корзина, избранное |
| `Controllers`, `Program.cs`, Swagger | `ViewModels`: оформление, заказы, `AdminViewModel` |
| | `Views` (XAML), стили |

Третьему участнику можно отдать админку (`AdminViewModel` + `AdminView.xaml`) и ПВЗ/категории на стороне API.

## Git: что сделать самим

```
git init && git add . && git commit -m "Initial solution"
git checkout -b feature/api      # студент 1
git checkout -b feature/wpf      # студент 2
```
Делайте небольшие коммиты («Добавил CartService», «Экран корзины» и т.д.) и слияния через pull request: оценка зависит от реального вклада каждого.

## Вопросы, которые зададут на защите

- Почему в WPF нельзя проверять 600 ₽ только скрытием кнопки? (Swagger обойдёт — проверка в `OrderService`.)
- Как хранится пароль и зачем соль? (`PasswordHasher`.)
- Почему цена лежит в `OrderItems`? (снимок цены.)
- Как считается рейтинг? (среднее по отзывам, не хранится.)
- Почему клиент не ходит в БД напрямую? (слои, безопасность, одна точка правил.)
- Что делает `[Authorize(Roles = "Admin")]` и откуда API знает роль? (JWT-токен, claim `role`.)

## Что проверено, а что нет

Проверено скриптами: все XAML-файлы — корректный XML; скобки в C# сбалансированы; в каждом файле есть нужные `using`;
все 33 вызова API из WPF совпадают с маршрутами контроллеров (метод + путь); все `{Binding ...}` в XAML указывают на существующие свойства и команды;
поля JSON, которые отправляет клиент, совпадают с DTO сервера.

Не проверено: **компиляция и реальный запуск** — см. ниже.

## Важно: код ещё не прогонялся

Проект написан без возможности запустить `dotnet build` в среде, где он создавался, поэтому его надо собрать и прогнать самим. При первой сборке могут вылезти мелкие опечатки или несовпадения версий пакетов. Если Visual Studio что-то подчеркнёт — исправьте по подсказке и пройдите сценарий: вход админом → товары → регистрация пользователя → корзина → заказ < 600 ₽ (только ПВЗ) → заказ ≥ 600 ₽ (доставка) → смена статуса админом.
