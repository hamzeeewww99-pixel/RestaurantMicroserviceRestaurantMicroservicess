$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
if (-not (Test-Path (Join-Path $root 'RestaurantMicroservices.sln'))) {
    throw 'ضع هذا الملف بجانب RestaurantMicroservices.sln ثم أعد تشغيله.'
}

$restaurantProject = Join-Path $root 'MicroserviceRestaurant'
$orderProject = Join-Path $root 'MicroserviceOrder'
$webProject = Join-Path $root 'RestaurantWeb'

$targets = @(
    (Join-Path $restaurantProject 'Models\MenuItem.cs'),
    (Join-Path $restaurantProject 'Controllers\MenuItemsController.cs'),
    (Join-Path $orderProject 'Models\OrderItem.cs'),
    (Join-Path $webProject 'Models\ApiModels.cs'),
    (Join-Path $webProject 'Controllers\CustomerController.cs'),
    (Join-Path $webProject 'Views\Customer\Index.cshtml'),
    (Join-Path $webProject 'wwwroot\css\site.css')
)
$optionalBackupTargets = @(
    (Join-Path $webProject 'Models\CartItemInput.cs'),
    (Join-Path $webProject 'wwwroot\js\customer-menu.js'),
    (Join-Path $webProject 'wwwroot\images\README.txt'),
    (Join-Path $restaurantProject 'Migrations\BackfillMenuItemImage.sql')
)
foreach ($file in $targets) {
    if (-not (Test-Path $file)) { throw "الملف المطلوب غير موجود: $file" }
}

# Add ImageUrl to the existing DTO before touching any files.
$apiPath = Join-Path $webProject 'Models\ApiModels.cs'
$apiText = Get-Content -LiteralPath $apiPath -Raw
$dtoPattern = '(?s)(public\s+(?:sealed\s+)?class\s+MenuItemDto\s*\{)(.*?)(\r?\n\})'
$dtoMatch = [regex]::Match($apiText, $dtoPattern)
if (-not $dtoMatch.Success) {
    throw 'لم أجد class MenuItemDto في Models\ApiModels.cs. لم يتم تعديل أي ملف. أرسل محتوى ApiModels.cs.'
}
if ($dtoMatch.Groups[2].Value -notmatch '\bImageUrl\b') {
    $newBody = $dtoMatch.Groups[2].Value + "`r`n    public string? ImageUrl { get; set; }"
    $apiTextUpdated = $apiText.Substring(0, $dtoMatch.Groups[1].Index + $dtoMatch.Groups[1].Length) + $newBody + $dtoMatch.Groups[3].Value + $apiText.Substring($dtoMatch.Index + $dtoMatch.Length)
} else {
    $apiTextUpdated = $apiText
}

$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$backupRoot = Join-Path $root "_backup_RestaurantShop_$stamp"
New-Item -ItemType Directory -Path $backupRoot -Force | Out-Null
foreach ($file in ($targets + $optionalBackupTargets)) {
    if (Test-Path $file) {
        $relative = $file.Substring($root.Length).TrimStart('\')
        $destination = Join-Path $backupRoot $relative
        $destinationDir = Split-Path $destination -Parent
        New-Item -ItemType Directory -Path $destinationDir -Force | Out-Null
        Copy-Item -LiteralPath $file -Destination $destination -Force
    }
}

function Write-Utf8File([string]$Path, [string]$Content) {
    $directory = Split-Path $Path -Parent
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
    Set-Content -LiteralPath $Path -Value $Content -Encoding UTF8
}

$menuItemModel = @'
using System.ComponentModel.DataAnnotations;

namespace MicroserviceRestaurant.Models;

public class MenuItem
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal Price { get; set; }

    public bool IsAvailable { get; set; } = true;

    public int RestaurantId { get; set; }

    [MaxLength(300)]
    public string? ImageUrl { get; set; }
}
'@

$menuItemsController = @'
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MicroserviceRestaurant.Data;
using MicroserviceRestaurant.Models;

namespace MicroserviceRestaurant.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MenuItemsController : ControllerBase
{
    private readonly RestaurantContext _db;
    public MenuItemsController(RestaurantContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MenuItem>>> GetAll([FromQuery] int? restaurantId)
    {
        var query = _db.MenuItems.AsNoTracking().AsQueryable();
        if (restaurantId.HasValue) query = query.Where(m => m.RestaurantId == restaurantId.Value);
        return await query.ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MenuItem>> GetById(int id)
    {
        var item = await _db.MenuItems.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<MenuItem>> Create(MenuItem item)
    {
        var restaurantExists = await _db.Restaurants.AnyAsync(r => r.Id == item.RestaurantId);
        if (!restaurantExists) return BadRequest("RestaurantId does not refer to an existing restaurant.");
        item.Id = 0;
        _db.MenuItems.Add(item);
        await _db.SaveChangesAsync();

        if (string.IsNullOrWhiteSpace(item.ImageUrl))
        {
            item.ImageUrl = $"/images/menu/{item.RestaurantId}/{item.Id}.jpg";
            await _db.SaveChangesAsync();
        }

        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, MenuItem input)
    {
        var item = await _db.MenuItems.FindAsync(id);
        if (item is null) return NotFound();
        var restaurantExists = await _db.Restaurants.AnyAsync(r => r.Id == input.RestaurantId);
        if (!restaurantExists) return BadRequest("RestaurantId does not refer to an existing restaurant.");
        item.Name = input.Name;
        item.Price = input.Price;
        item.IsAvailable = input.IsAvailable;
        item.RestaurantId = input.RestaurantId;
        if (!string.IsNullOrWhiteSpace(input.ImageUrl)) item.ImageUrl = input.ImageUrl;
        if (string.IsNullOrWhiteSpace(item.ImageUrl)) item.ImageUrl = $"/images/menu/{item.RestaurantId}/{item.Id}.jpg";
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _db.MenuItems.FindAsync(id);
        if (item is null) return NotFound();
        _db.MenuItems.Remove(item);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
'@

$orderItemModel = @'
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace MicroserviceOrder.Models;

public class OrderItem
{
    public int Id { get; set; }
    public int FoodOrderId { get; set; }
    public int MenuItemId { get; set; }

    [ValidateNever]
    [MaxLength(100)]
    public string MenuItemName { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; } = 1;
}
'@

$cartInputModel = @'
namespace RestaurantWeb.Models;

public class CartItemInput
{
    public int MenuItemId { get; set; }
    public int Quantity { get; set; }
}
'@

$customerController = @'
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantWeb.Models;

namespace RestaurantWeb.Controllers;

[Authorize(Roles = "Customer")]
public class CustomerController : Controller
{
    private readonly IHttpClientFactory _factory;
    public CustomerController(IHttpClientFactory factory) => _factory = factory;

    public async Task<IActionResult> Index()
    {
        var restaurantClient = _factory.CreateClient("Restaurant");
        var orderClient = _factory.CreateClient("Order");
        var vm = new CustomerDashboardViewModel();

        try
        {
            vm.Restaurants = await restaurantClient.GetFromJsonAsync<List<RestaurantDto>>("api/restaurants") ?? new();
            var allOrders = await orderClient.GetFromJsonAsync<List<FoodOrderDto>>("api/orders") ?? new();
            vm.Orders = allOrders
                .Where(o => string.Equals(o.CustomerName, User.Identity?.Name, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(o => o.CreatedAt)
                .ToList();
        }
        catch (HttpRequestException)
        {
            TempData["Message"] = "Не удалось подключиться к службам. Убедитесь, что службы ресторанов и заказов запущены.";
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(int restaurantId, string deliveryAddress, List<CartItemInput> items)
    {
        if (restaurantId <= 0 || string.IsNullOrWhiteSpace(deliveryAddress) || items is null || items.Count == 0 || items.Any(i => i.MenuItemId <= 0 || i.Quantity <= 0))
        {
            TempData["Message"] = "Добавьте блюда в корзину и укажите корректный адрес доставки.";
            return RedirectToAction(nameof(Index));
        }

        var restaurantClient = _factory.CreateClient("Restaurant");
        var orderClient = _factory.CreateClient("Order");
        var paymentClient = _factory.CreateClient("Payment");

        try
        {
            var checkedItems = new List<(MenuItemDto Item, int Quantity)>();
            foreach (var cartItem in items)
            {
                var menuItem = await restaurantClient.GetFromJsonAsync<MenuItemDto>($"api/menuitems/{cartItem.MenuItemId}");
                if (menuItem is null || menuItem.RestaurantId != restaurantId || !menuItem.IsAvailable)
                {
                    TempData["Message"] = "Одно из блюд недоступно или не относится к выбранному ресторану.";
                    return RedirectToAction(nameof(Index));
                }
                checkedItems.Add((menuItem, cartItem.Quantity));
            }

            var payload = new
            {
                CustomerName = User.Identity?.Name ?? "Customer",
                DeliveryAddress = deliveryAddress.Trim(),
                RestaurantId = restaurantId,
                Items = checkedItems.Select(x => new { MenuItemId = x.Item.Id, Quantity = x.Quantity }).ToArray()
            };

            using var response = await orderClient.PostAsJsonAsync("api/orders", payload);
            if (!response.IsSuccessStatusCode)
            {
                TempData["Message"] = "Не удалось создать заказ: " + await response.Content.ReadAsStringAsync();
                return RedirectToAction(nameof(Index));
            }

            var createdOrder = await response.Content.ReadFromJsonAsync<FoodOrderDto>();
            if (createdOrder is null)
            {
                TempData["Message"] = "Заказ создан, но не удалось получить его номер.";
                return RedirectToAction(nameof(Index));
            }

            var total = checkedItems.Sum(x => x.Item.Price * x.Quantity);
            try
            {
                using var paymentResponse = await paymentClient.PostAsJsonAsync("api/payments", new
                {
                    OrderId = createdOrder.Id,
                    Amount = total,
                    Status = "Pending"
                });

                TempData["Message"] = paymentResponse.IsSuccessStatusCode
                    ? $"Заказ №{createdOrder.Id} успешно оформлен. Статус оплаты: Pending."
                    : $"Заказ №{createdOrder.Id} создан, но запись об оплате не сохранена: {await paymentResponse.Content.ReadAsStringAsync()}";
            }
            catch (HttpRequestException)
            {
                TempData["Message"] = $"Заказ №{createdOrder.Id} создан. Сервис оплаты временно недоступен.";
            }
        }
        catch (HttpRequestException)
        {
            TempData["Message"] = "Не удалось подключиться к одной из служб. Проверьте, запущены ли микросервисы.";
        }
        catch (TaskCanceledException)
        {
            TempData["Message"] = "Истекло время ожидания ответа от служб. Попробуйте ещё раз.";
        }

        return RedirectToAction(nameof(Index));
    }
}
'@

$customerView = @'
@model CustomerDashboardViewModel
@{
    ViewData["Title"] = "Клиент";
    var firstRestaurantId = Model.Restaurants.FirstOrDefault()?.Id;
}

<div class="page-heading">
    <div><span class="eyebrow">ДОСТАВКА ЕДЫ</span><h1>Добро пожаловать, @User.Identity?.Name</h1><p>Выберите ресторан, добавьте любимые блюда в корзину и оформите заказ.</p></div>
    <div class="heading-icon">🥡</div>
</div>

@if (!Model.Restaurants.Any())
{
    <div class="section-card"><h2>Рестораны</h2><p class="text-muted mb-0">Рестораны пока не найдены. Проверьте работу службы ресторанов.</p></div>
}
else
{
    <section class="restaurant-picker mb-4">
        <div class="section-title"><div><span class="eyebrow">ВЫБЕРИТЕ РЕСТОРАН</span><h2>Наши рестораны</h2></div></div>
        <div class="restaurant-tabs" id="restaurant-tabs">
            @foreach (var restaurant in Model.Restaurants)
            {
                <button type="button" class="restaurant-tab @(restaurant.Id == firstRestaurantId ? "active" : "")" data-restaurant-id="@restaurant.Id">@restaurant.Name</button>
            }
        </div>
    </section>

    <div class="row g-4 align-items-start">
        <div class="col-12 col-xl-8">
            @foreach (var restaurant in Model.Restaurants)
            {
                <section class="menu-grid @(restaurant.Id == firstRestaurantId ? "" : "d-none")" data-restaurant-menu="@restaurant.Id">
                    <div class="section-title menu-heading"><div><span class="eyebrow">МЕНЮ РЕСТОРАНА</span><h2>@restaurant.Name</h2></div></div>
                    @if (!restaurant.MenuItems.Any(m => m.IsAvailable))
                    {
                        <div class="section-card"><p class="text-muted mb-0">В этом ресторане пока нет доступных блюд.</p></div>
                    }
                    else
                    {
                        <div class="meal-grid">
                            @foreach (var item in restaurant.MenuItems.Where(m => m.IsAvailable))
                            {
                                var imageUrl = string.IsNullOrWhiteSpace(item.ImageUrl) ? $"/images/menu/{restaurant.Id}/{item.Id}.jpg" : item.ImageUrl;
                                <article class="meal-card">
                                    <div class="meal-image-wrap">
                                        <img class="meal-image" src="@imageUrl" alt="@item.Name" loading="lazy" onerror="this.hidden=true;this.nextElementSibling.hidden=false;" />
                                        <div class="meal-image-placeholder" hidden>🍽️</div>
                                    </div>
                                    <div class="meal-info">
                                        <h3>@item.Name</h3>
                                        <div class="meal-card-bottom"><strong>@item.Price.ToString("0.00") ₽</strong><button type="button" class="btn btn-primary btn-add-cart" data-restaurant-id="@restaurant.Id" data-restaurant-name="@restaurant.Name" data-item-id="@item.Id" data-item-name="@item.Name" data-item-price="@item.Price.ToString(System.Globalization.CultureInfo.InvariantCulture)" data-item-image="@imageUrl">+ Добавить</button></div>
                                    </div>
                                </article>
                            }
                        </div>
                    }
                </section>
            }
        </div>

        <div class="col-12 col-xl-4">
            <aside class="cart-card" id="shopping-cart">
                <div class="cart-title"><h2>🛒 Корзина</h2><span class="count-pill" id="cart-count">0</span></div>
                <p class="small text-muted" id="cart-restaurant-name">Добавьте блюда из меню</p>
                <div id="cart-items" class="cart-items"><div class="cart-empty">Корзина пока пуста</div></div>
                <div class="cart-total"><span>Итого</span><strong id="cart-total">0.00 ₽</strong></div>
                <form asp-action="PlaceOrder" method="post" id="checkout-form">
                    @Html.AntiForgeryToken()
                    <input type="hidden" name="restaurantId" id="checkout-restaurant-id" />
                    <div id="cart-hidden-items"></div>
                    <label class="form-label" for="deliveryAddress">Адрес доставки</label>
                    <input class="form-control mb-3" id="deliveryAddress" name="deliveryAddress" maxlength="250" placeholder="Владимир, Россия" required />
                    <button class="btn btn-primary w-100" type="submit" id="checkout-button" disabled>Оформить заказ</button>
                </form>
                <p class="small text-muted mt-3 mb-0">Оплата регистрируется в тестовом режиме со статусом Pending. Реальная платёжная система не подключена.</p>
            </aside>
        </div>
    </div>
}

<div class="section-card mt-4">
    <div class="section-title"><div><span class="eyebrow">ИСТОРИЯ ЗАКАЗОВ</span><h2>Мои заказы</h2></div><span class="count-pill">@Model.Orders.Count</span></div>
    @if (!Model.Orders.Any())
    {
        <div class="empty-state"><div class="empty-icon">🧾</div><h3>Заказов пока нет</h3><p>Ваши оформленные заказы будут отображаться здесь.</p></div>
    }
    else
    {
        <div class="table-responsive"><table class="table align-middle data-table"><thead><tr><th>Номер</th><th>Блюда</th><th>Адрес</th><th>Сумма</th><th>Статус</th><th>Дата</th></tr></thead><tbody>
        @foreach (var order in Model.Orders)
        {
            <tr><td class="fw-bold">#@order.Id</td><td>@string.Join(", ", order.Items.Select(i => $"{i.MenuItemName} × {i.Quantity}"))</td><td>@order.DeliveryAddress</td><td class="fw-semibold">@order.Total.ToString("0.00") ₽</td><td><span class="status-pill">@order.Status</span></td><td>@order.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm")</td></tr>
        }
        </tbody></table></div>
    }
</div>

@section Scripts {
    <script src="~/js/customer-menu.js" asp-append-version="true"></script>
}
'@

$customerJs = @'
(() => {
    "use strict";
    const storageKey = "restaurant-shopping-cart-v1";
    const readCart = () => {
        try {
            const value = JSON.parse(localStorage.getItem(storageKey) || "null");
            if (value && Array.isArray(value.items)) return value;
        } catch { }
        return { restaurantId: null, restaurantName: "", items: [] };
    };
    let cart = readCart();
    const tabs = document.getElementById("restaurant-tabs");
    const cartItems = document.getElementById("cart-items");
    const cartCount = document.getElementById("cart-count");
    const cartTotal = document.getElementById("cart-total");
    const restaurantName = document.getElementById("cart-restaurant-name");
    const checkoutForm = document.getElementById("checkout-form");
    const checkoutButton = document.getElementById("checkout-button");
    const restaurantInput = document.getElementById("checkout-restaurant-id");
    const hiddenItems = document.getElementById("cart-hidden-items");
    if (!tabs || !cartItems || !checkoutForm) return;

    const money = value => `${Number(value).toFixed(2)} ₽`;
    const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, ch => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[ch]));
    const save = () => localStorage.setItem(storageKey, JSON.stringify(cart));

    function render() {
        const count = cart.items.reduce((sum, item) => sum + item.quantity, 0);
        const total = cart.items.reduce((sum, item) => sum + item.price * item.quantity, 0);
        cartCount.textContent = String(count);
        cartTotal.textContent = money(total);
        restaurantName.textContent = cart.items.length ? `Ресторан: ${cart.restaurantName}` : "Добавьте блюда из меню";
        checkoutButton.disabled = cart.items.length === 0;
        restaurantInput.value = cart.restaurantId ?? "";
        if (!cart.items.length) {
            cartItems.innerHTML = '<div class="cart-empty">Корзина пока пуста</div>';
            return;
        }
        cartItems.innerHTML = cart.items.map(item => `
            <div class="cart-line">
                <div class="cart-line-main"><strong>${escapeHtml(item.name)}</strong><small>${money(item.price)} за шт.</small></div>
                <div class="cart-line-controls">
                    <button type="button" class="quantity-button" data-cart-action="decrease" data-item-id="${item.id}" aria-label="Уменьшить количество">−</button>
                    <span>${item.quantity}</span>
                    <button type="button" class="quantity-button" data-cart-action="increase" data-item-id="${item.id}" aria-label="Увеличить количество">+</button>
                    <button type="button" class="remove-cart-item" data-cart-action="remove" data-item-id="${item.id}">Удалить</button>
                </div>
            </div>`).join("");
    }

    tabs.addEventListener("click", event => {
        const button = event.target.closest("[data-restaurant-id]");
        if (!button) return;
        const id = Number(button.dataset.restaurantId);
        tabs.querySelectorAll(".restaurant-tab").forEach(tab => tab.classList.toggle("active", tab === button));
        document.querySelectorAll("[data-restaurant-menu]").forEach(menu => menu.classList.toggle("d-none", Number(menu.dataset.restaurantMenu) !== id));
    });

    document.addEventListener("click", event => {
        const addButton = event.target.closest(".btn-add-cart");
        if (addButton) {
            const restaurantId = Number(addButton.dataset.restaurantId);
            if (cart.items.length && cart.restaurantId !== restaurantId) {
                const accepted = confirm("В корзине уже есть блюда из другого ресторана. Очистить корзину и добавить блюдо из этого ресторана?");
                if (!accepted) return;
                cart = { restaurantId: null, restaurantName: "", items: [] };
            }
            cart.restaurantId = restaurantId;
            cart.restaurantName = addButton.dataset.restaurantName || "";
            const itemId = Number(addButton.dataset.itemId);
            const existing = cart.items.find(item => item.id === itemId);
            if (existing) existing.quantity += 1;
            else cart.items.push({ id: itemId, name: addButton.dataset.itemName, price: Number(addButton.dataset.itemPrice), imageUrl: addButton.dataset.itemImage, quantity: 1 });
            save(); render();
            return;
        }
        const actionButton = event.target.closest("[data-cart-action]");
        if (!actionButton) return;
        const itemId = Number(actionButton.dataset.itemId);
        const item = cart.items.find(entry => entry.id === itemId);
        if (!item) return;
        if (actionButton.dataset.cartAction === "increase") item.quantity += 1;
        if (actionButton.dataset.cartAction === "decrease") item.quantity -= 1;
        if (actionButton.dataset.cartAction === "remove" || item.quantity <= 0) cart.items = cart.items.filter(entry => entry.id !== itemId);
        if (!cart.items.length) cart = { restaurantId: null, restaurantName: "", items: [] };
        save(); render();
    });

    checkoutForm.addEventListener("submit", event => {
        if (!cart.items.length || !cart.restaurantId) {
            event.preventDefault();
            alert("Добавьте хотя бы одно блюдо в корзину.");
            return;
        }
        if (!document.getElementById("deliveryAddress").value.trim()) {
            event.preventDefault();
            alert("Укажите адрес доставки.");
            return;
        }
        hiddenItems.innerHTML = "";
        cart.items.forEach((item, index) => {
            const id = document.createElement("input");
            id.type = "hidden"; id.name = `items[${index}].MenuItemId`; id.value = String(item.id); id.className = "cart-generated";
            const quantity = document.createElement("input");
            quantity.type = "hidden"; quantity.name = `items[${index}].Quantity`; quantity.value = String(item.quantity); quantity.className = "cart-generated";
            hiddenItems.append(id, quantity);
        });
        localStorage.removeItem(storageKey);
    });

    render();
})();
'@

$cssAppend = @'

/* Restaurant selector, menu cards and shopping cart */
body {
    background-color: #202a39;
    background-image: linear-gradient(rgba(13, 22, 35, .76), rgba(13, 22, 35, .80)), url('/images/background.jpg');
    background-position: center;
    background-size: cover;
    background-repeat: no-repeat;
    background-attachment: fixed;
}
.page-heading h1 { color: #fff; }
.page-heading p { color: rgba(255,255,255,.82); }
.restaurant-picker, .cart-card, .menu-grid { min-width: 0; }
.restaurant-picker { background: rgba(255,255,255,.96); border: 1px solid var(--line); border-radius: 18px; padding: 20px 22px; box-shadow: 0 8px 28px #101a2b20; }
.restaurant-tabs { display: flex; gap: 10px; overflow-x: auto; padding: 2px 2px 8px; scrollbar-width: thin; }
.restaurant-tab { flex: 0 0 auto; border: 1px solid #e1e6ed; background: #fff; color: var(--ink); border-radius: 999px; padding: 10px 18px; font-weight: 700; transition: .18s ease; }
.restaurant-tab:hover, .restaurant-tab.active { color: #fff; background: var(--brand); border-color: var(--brand); }
.menu-heading { padding: 18px 20px; background: rgba(255,255,255,.96); border: 1px solid var(--line); border-radius: 16px; }
.meal-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 16px; }
.meal-card { overflow: hidden; min-width: 0; background: rgba(255,255,255,.98); border: 1px solid var(--line); border-radius: 16px; box-shadow: 0 8px 24px #101a2b18; }
.meal-image-wrap { position: relative; aspect-ratio: 16 / 10; overflow: hidden; background: linear-gradient(135deg,#e9edf2,#d9e0e8); }
.meal-image { display: block; width: 100%; height: 100%; object-fit: cover; transition: transform .25s ease; }
.meal-card:hover .meal-image { transform: scale(1.035); }
.meal-image-placeholder { width: 100%; height: 100%; display: grid; place-items: center; font-size: 3rem; }
.meal-info { padding: 15px; }
.meal-info h3 { margin: 0 0 14px; font-size: 1.05rem; font-weight: 800; }
.meal-card-bottom { display: flex; align-items: center; justify-content: space-between; gap: 8px; }
.meal-card-bottom strong { color: var(--ink); white-space: nowrap; }
.btn-add-cart { white-space: nowrap; font-size: .86rem; }
.cart-card { position: sticky; top: 18px; padding: 20px; background: rgba(255,255,255,.98); border: 1px solid var(--line); border-radius: 18px; box-shadow: 0 8px 28px #101a2b20; }
.cart-title { display: flex; align-items: center; justify-content: space-between; gap: 10px; }
.cart-title h2 { margin: 0; font-size: 1.25rem; font-weight: 800; }
.cart-items { display: grid; gap: 10px; }
.cart-empty { padding: 22px 10px; text-align: center; color: var(--muted); background: var(--soft); border-radius: 12px; }
.cart-line { display: flex; justify-content: space-between; align-items: center; gap: 8px; padding: 11px 0; border-bottom: 1px solid var(--line); }
.cart-line-main { display: grid; gap: 3px; min-width: 0; }
.cart-line-main strong { overflow-wrap: anywhere; font-size: .92rem; }
.cart-line-main small { color: var(--muted); }
.cart-line-controls { display: flex; align-items: center; gap: 7px; flex-wrap: wrap; justify-content: flex-end; }
.quantity-button { width: 28px; height: 28px; border: 1px solid #dfe5ec; border-radius: 50%; background: #fff; color: var(--ink); font-weight: 800; line-height: 1; }
.quantity-button:hover { background: #fff0e9; border-color: var(--brand); }
.remove-cart-item { border: 0; padding: 2px 4px; background: transparent; color: #b42318; font-size: .75rem; }
.cart-total { display: flex; justify-content: space-between; align-items: center; margin: 17px 0; padding-top: 14px; border-top: 1px solid var(--line); font-weight: 800; }
.cart-total strong { font-size: 1.25rem; color: var(--brand); }
.section-card, .login-card { background: rgba(255,255,255,.97); }
@media (max-width: 767px) {
    .meal-grid { grid-template-columns: 1fr; }
    .cart-card { position: static; }
    .meal-card-bottom { align-items: flex-start; }
}
'@

# Write backups first, then apply the prepared changes.
Write-Utf8File (Join-Path $restaurantProject 'Models\MenuItem.cs') $menuItemModel
Write-Utf8File (Join-Path $restaurantProject 'Controllers\MenuItemsController.cs') $menuItemsController
Write-Utf8File (Join-Path $orderProject 'Models\OrderItem.cs') $orderItemModel
Write-Utf8File $apiPath $apiTextUpdated
Write-Utf8File (Join-Path $webProject 'Models\CartItemInput.cs') $cartInputModel
Write-Utf8File (Join-Path $webProject 'Controllers\CustomerController.cs') $customerController
Write-Utf8File (Join-Path $webProject 'Views\Customer\Index.cshtml') $customerView
Write-Utf8File (Join-Path $webProject 'wwwroot\js\customer-menu.js') $customerJs

$cssPath = Join-Path $webProject 'wwwroot\css\site.css'
$cssText = Get-Content -LiteralPath $cssPath -Raw
if ($cssText -notmatch 'Restaurant selector, menu cards and shopping cart') {
    Add-Content -LiteralPath $cssPath -Value $cssAppend -Encoding UTF8
}

$imagesRoot = Join-Path $webProject 'wwwroot\images'
New-Item -ItemType Directory -Path (Join-Path $imagesRoot 'menu') -Force | Out-Null
$backfillSql = @'
UPDATE dbo.MenuItems
SET ImageUrl = CONCAT('/images/menu/', RestaurantId, '/', Id, '.jpg')
WHERE ImageUrl IS NULL OR LTRIM(RTRIM(ImageUrl)) = '';
'@
Write-Utf8File (Join-Path $restaurantProject 'Migrations\BackfillMenuItemImage.sql') $backfillSql

$readme = @'
IMAGE PLACEMENT GUIDE

Background image:
  wwwroot/images/background.jpg

Meal images use this naming convention:
  wwwroot/images/menu/{RestaurantId}/{MenuItemId}.jpg

Examples:
  wwwroot/images/menu/1/1.jpg
  wwwroot/images/menu/1/2.jpg
  wwwroot/images/menu/2/5.jpg

Supported common formats can be used by changing the ImageUrl in the database/API.
The current automatic default path uses .jpg.
The image files are served by RestaurantWeb; ImageUrl is stored with each MenuItem in RestaurantDB.
'@
Write-Utf8File (Join-Path $imagesRoot 'README.txt') $readme

Write-Host ''
Write-Host 'Restaurant menu and shopping cart files installed.' -ForegroundColor Green
Write-Host "Backup: $backupRoot" -ForegroundColor Yellow
Write-Host ''
Write-Host 'NEXT REQUIRED STEP: create and apply the EF Core migration for ImageUrl.' -ForegroundColor Cyan
Write-Host 'In Visual Studio: Tools > NuGet Package Manager > Package Manager Console, then run:' -ForegroundColor Cyan
Write-Host 'Add-Migration AddMenuItemImage -Project MicroserviceRestaurant -StartupProject MicroserviceRestaurant' -ForegroundColor White
Write-Host 'Update-Database -Project MicroserviceRestaurant -StartupProject MicroserviceRestaurant' -ForegroundColor White
Write-Host 'Optional data backfill SQL: MicroserviceRestaurant\Migrations\BackfillMenuItemImage.sql (run after the migration to assign paths to existing meals).' -ForegroundColor Yellow
Write-Host ''
Write-Host 'Then build MicroserviceRestaurant, MicroserviceOrder and RestaurantWeb.' -ForegroundColor Cyan
