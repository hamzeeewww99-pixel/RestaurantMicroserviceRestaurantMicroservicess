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
