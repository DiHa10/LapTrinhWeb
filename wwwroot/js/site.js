// Premium High-Tech Light/Dark Theme Switcher Logic
document.addEventListener("DOMContentLoaded", function () {
    const body = document.body;
    const themeBtn = document.getElementById("themeToggleBtn");
    
    if (!themeBtn) return;
    
    const darkIcon = themeBtn.querySelector(".theme-icon-dark");
    const lightIcon = themeBtn.querySelector(".theme-icon-light");

    // 1. Load theme preference from localStorage or default to current HTML class
    const savedTheme = localStorage.getItem("theme");
    if (savedTheme) {
        body.classList.remove("theme-light", "theme-dark");
        body.classList.add(savedTheme);
    }

    // 2. Adjust toggle button icon states initially
    updateThemeIcons();

    // 3. Add click event listener to the switcher button with robust class toggling
    themeBtn.addEventListener("click", function () {
        if (body.classList.contains("theme-dark")) {
            body.classList.remove("theme-dark");
            body.classList.add("theme-light");
            localStorage.setItem("theme", "theme-light");
        } else {
            body.classList.remove("theme-light");
            body.classList.add("theme-dark");
            localStorage.setItem("theme", "theme-dark");
        }
        updateThemeIcons();
    });

    function updateThemeIcons() {
        if (body.classList.contains("theme-dark")) {
            darkIcon.style.display = "none";
            lightIcon.style.display = "inline-block";
        } else {
            darkIcon.style.display = "inline-block";
            lightIcon.style.display = "none";
        }
    }

    // 4. Scroll Reveal Animation for Product Cards
    const cards = document.querySelectorAll(".product-card");
    if (cards.length > 0) {
        cards.forEach((card, index) => {
            card.style.opacity = "0";
            card.style.transform = "translateY(25px)";
            card.style.transition = "opacity 0.6s cubic-bezier(0.4, 0, 0.2, 1), transform 0.6s cubic-bezier(0.4, 0, 0.2, 1)";
            card.style.transitionDelay = `${(index % 3) * 0.1}s`;
        });

        const revealObserver = new IntersectionObserver((entries, observer) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    entry.target.style.opacity = "1";
                    entry.target.style.transform = "translateY(0)";
                    observer.unobserve(entry.target);
                }
            });
        }, {
            threshold: 0.1,
            rootMargin: "0px 0px -50px 0px"
        });

        cards.forEach(card => revealObserver.observe(card));
    }

    // --- SHOPPING CART AJAX SYSTEM ---
    
    // Toast Notification System
    const toastContainer = document.getElementById("toastContainer");
    
    window.showToast = function(message, type = "success") {
        const container = toastContainer || document.getElementById("toastContainer");
        if (!container) return;
        
        const toast = document.createElement("div");
        toast.className = "toast-custom";
        
        let iconHtml = '<i class="fa-solid fa-circle-check toast-icon-custom"></i>';
        if (type === "error") {
            iconHtml = '<i class="fa-solid fa-circle-exclamation toast-icon-custom" style="color: #ef4444;"></i>';
            toast.style.borderLeftColor = "#ef4444";
        } else if (type === "info") {
            iconHtml = '<i class="fa-solid fa-circle-info toast-icon-custom" style="color: #3b82f6;"></i>';
            toast.style.borderLeftColor = "#3b82f6";
        } else if (type === "warning") {
            iconHtml = '<i class="fa-solid fa-triangle-exclamation toast-icon-custom" style="color: #f59e0b;"></i>';
            toast.style.borderLeftColor = "#f59e0b";
        }
        
        toast.innerHTML = `
            ${iconHtml}
            <div class="toast-content-custom">${message}</div>
            <button type="button" class="toast-close-custom" onclick="this.parentElement.remove()">
                <i class="fa-solid fa-xmark"></i>
            </button>
        `;
        
        container.appendChild(toast);
        
        // Trigger reflow to start transition
        toast.offsetHeight;
        toast.classList.add("show");
        
        // Auto-remove after 4 seconds
        setTimeout(() => {
            toast.classList.remove("show");
            setTimeout(() => {
                toast.remove();
            }, 400);
        }, 4000);
    };
    
    const showToast = window.showToast;

    function formatVND(value) {
        return new Intl.NumberFormat('vi-VN').format(value) + ' đ';
    }

    function updateCartBadge(count) {
        const badge = document.getElementById("cartCountBadge");
        if (!badge) return;
        
        badge.innerText = count;
        if (count > 0) {
            badge.style.display = "flex";
            badge.classList.remove("bounce-animation");
            // Force redraw/reflow
            badge.offsetWidth;
            badge.classList.add("bounce-animation");
        } else {
            badge.style.display = "none";
        }
    }

    // Intercept Add to Cart clicks
    document.addEventListener("click", function (event) {
        const btn = event.target.closest(".btn-add-to-cart");
        if (!btn) return;
        
        event.preventDefault();
        event.stopPropagation();
        
        const productId = btn.getAttribute("data-product-id");
        if (!productId) return;
        
        // Add loading state style
        const originalHtml = btn.innerHTML;
        btn.innerHTML = '<i class="fa-solid fa-circle-notch fa-spin"></i>';
        btn.disabled = true;
        
        $.ajax({
            url: "/api/cart/add",
            type: "POST",
            contentType: "application/json",
            data: JSON.stringify({ productId: parseInt(productId), quantity: 1 }),
            success: function (response) {
                if (response.success) {
                    updateCartBadge(response.cartCount);
                    showToast("Đã thêm sản phẩm vào giỏ hàng!");
                } else {
                    showToast("Có lỗi xảy ra khi thêm vào giỏ hàng.", "error");
                }
            },
            error: function () {
                showToast("Không thể kết nối đến hệ thống.", "error");
            },
            complete: function () {
                btn.innerHTML = originalHtml;
                btn.disabled = false;
            }
        });
    });

    // Cart Page quantity buttons & deletion
    document.addEventListener("click", function (event) {
        // 1. Decrease Quantity
        const decreaseBtn = event.target.closest(".btn-decrease");
        if (decreaseBtn) {
            const productId = decreaseBtn.getAttribute("data-product-id");
            const input = document.querySelector(`.quantity-input[data-product-id="${productId}"]`);
            if (!input) return;
            
            let currentQty = parseInt(input.value) || 1;
            const newQty = currentQty - 1;
            
            if (newQty <= 0) {
                if (!confirm("Bạn có chắc chắn muốn xóa sản phẩm này khỏi giỏ hàng?")) {
                    return;
                }
            }
            
            updateQuantityAjax(productId, newQty, input);
        }
        
        // 2. Increase Quantity
        const increaseBtn = event.target.closest(".btn-increase");
        if (increaseBtn) {
            const productId = increaseBtn.getAttribute("data-product-id");
            const input = document.querySelector(`.quantity-input[data-product-id="${productId}"]`);
            if (!input) return;
            
            let currentQty = parseInt(input.value) || 1;
            const newQty = currentQty + 1;
            
            updateQuantityAjax(productId, newQty, input);
        }
        
        // 3. Remove Item
        const removeBtn = event.target.closest(".btn-remove-item");
        if (removeBtn) {
            if (!confirm("Bạn có chắc chắn muốn xóa sản phẩm này?")) {
                return;
            }
            
            const productId = removeBtn.getAttribute("data-product-id");
            removeItemAjax(productId);
        }
        
        // 4. Clear Cart
        const clearBtn = event.target.closest(".btn-clear-cart");
        if (clearBtn) {
            if (!confirm("Bạn có chắc chắn muốn xóa toàn bộ sản phẩm trong giỏ hàng?")) {
                return;
            }
            
            clearCartAjax();
        }
    });

    function updateQuantityAjax(productId, quantity, inputElement) {
        $.ajax({
            url: "/api/cart/update",
            type: "POST",
            contentType: "application/json",
            data: JSON.stringify({ productId: parseInt(productId), quantity: parseInt(quantity) }),
            success: function (response) {
                if (response.success) {
                    updateCartBadge(response.cartCount);
                    
                    if (response.removed) {
                        // Remove row from DOM with animation
                        const row = document.querySelector(`.cart-item-row[data-product-id="${productId}"]`);
                        if (row) {
                            row.style.opacity = "0";
                            row.style.transform = "translateX(-20px)";
                            setTimeout(() => {
                                row.remove();
                                checkCartEmptyState(response.cartCount);
                            }, 300);
                        }
                        showToast("Đã xóa sản phẩm khỏi giỏ hàng!");
                    } else {
                        // Update input value
                        inputElement.value = quantity;
                        // Update item subtotal
                        const subtotalSpan = document.querySelector(`.item-total-price[data-product-id="${productId}"]`);
                        if (subtotalSpan) {
                            subtotalSpan.innerText = formatVND(response.itemTotal);
                        }
                        // Update cart totals
                        updateCartTotals(response.cartTotal);
                    }
                } else {
                    showToast("Không thể cập nhật số lượng.", "error");
                }
            },
            error: function () {
                showToast("Không thể kết nối đến hệ thống.", "error");
            }
        });
    }

    function removeItemAjax(productId) {
        $.ajax({
            url: "/api/cart/remove/" + productId,
            type: "DELETE",
            success: function (response) {
                if (response.success) {
                    updateCartBadge(response.cartCount);
                    
                    // Remove row from DOM
                    const row = document.querySelector(`.cart-item-row[data-product-id="${productId}"]`);
                    if (row) {
                        row.style.opacity = "0";
                        row.style.transform = "translateX(-20px)";
                        setTimeout(() => {
                            row.remove();
                            checkCartEmptyState(response.cartCount);
                        }, 300);
                    }
                    
                    updateCartTotals(response.cartTotal);
                    showToast("Đã xóa sản phẩm khỏi giỏ hàng!");
                } else {
                    showToast("Không thể xóa sản phẩm.", "error");
                }
            },
            error: function () {
                showToast("Không thể kết nối đến hệ thống.", "error");
            }
        });
    }

    function clearCartAjax() {
        $.ajax({
            url: "/api/cart/clear",
            type: "DELETE",
            success: function (response) {
                if (response.success) {
                    updateCartBadge(0);
                    
                    const list = document.getElementById("cartItemsList");
                    if (list) {
                        list.style.opacity = "0";
                        setTimeout(() => {
                            list.innerHTML = "";
                            checkCartEmptyState(0);
                        }, 300);
                    }
                    showToast("Đã xóa toàn bộ giỏ hàng!");
                } else {
                    showToast("Không thể xóa giỏ hàng.", "error");
                }
            },
            error: function () {
                showToast("Không thể kết nối đến hệ thống.", "error");
            }
        });
    }

    function updateCartTotals(total) {
        const subtotal = document.getElementById("cartSubtotal");
        const grandTotal = document.getElementById("cartTotal");
        
        if (subtotal) subtotal.innerText = formatVND(total);
        if (grandTotal) grandTotal.innerText = formatVND(total);
    }

    function checkCartEmptyState(cartCount) {
        if (cartCount === 0) {
            const emptyState = document.getElementById("emptyCartState");
            const contentState = document.getElementById("cartContentState");
            
            if (emptyState && contentState) {
                contentState.style.display = "none";
                emptyState.style.display = "block";
                
                // Trigger animation for empty showroom
                emptyState.style.opacity = "0";
                emptyState.style.transform = "translateY(15px)";
                emptyState.offsetHeight; // force reflow
                emptyState.style.transition = "opacity 0.4s ease, transform 0.4s ease";
                emptyState.style.opacity = "1";
                emptyState.style.transform = "translateY(0)";
            }
        }
    }

    // --- CHATBOT WIDGET INTERACTION SYSTEM ---
    const chatbotBubble = document.getElementById("chatbotBubble");
    const chatbotBox = document.getElementById("chatbotBox");
    const chatbotCloseBtn = document.getElementById("chatbotCloseBtn");
    const chatbotForm = document.getElementById("chatbotForm");
    const chatbotInput = document.getElementById("chatbotInput");
    const chatbotBody = document.getElementById("chatbotBody");

    if (chatbotBubble && chatbotBox && chatbotCloseBtn && chatbotForm && chatbotInput && chatbotBody) {
        // Toggle Open/Close
        chatbotBubble.addEventListener("click", function () {
            if (chatbotBox.style.display === "none") {
                chatbotBox.style.display = "flex";
                scrollToBottom();
                chatbotInput.focus();
            } else {
                chatbotBox.style.display = "none";
            }
        });

        chatbotCloseBtn.addEventListener("click", function () {
            chatbotBox.style.display = "none";
        });

        // Restore chat history from sessionStorage
        restoreChatHistory();

        // Send message event
        chatbotForm.addEventListener("submit", function (e) {
            e.preventDefault();
            const message = chatbotInput.value.trim();
            if (!message) return;

            // Clear input
            chatbotInput.value = "";

            // Append User Message
            appendMessage(message, "user");
            saveToHistory(message, "user");

            // Show Typing Indicator
            showTypingIndicator();

            // Send Ajax Request
            $.ajax({
                url: "/api/chatbot/ask",
                type: "POST",
                contentType: "application/json",
                data: JSON.stringify({ message: message }),
                success: function (response) {
                    removeTypingIndicator();
                    if (response && response.response) {
                        appendMessage(response.response, "bot");
                        saveToHistory(response.response, "bot");
                    } else {
                        const errMsg = "Rất tiếc, hệ thống đang bận. Bạn vui lòng thử lại sau.";
                        appendMessage(errMsg, "bot");
                        saveToHistory(errMsg, "bot");
                    }
                },
                error: function () {
                    removeTypingIndicator();
                    const errMsg = "Không thể kết nối đến máy chủ trợ lý ảo.";
                    appendMessage(errMsg, "bot");
                    saveToHistory(errMsg, "bot");
                }
            });
        });

        function appendMessage(text, sender) {
            const msgDiv = document.createElement("div");
            msgDiv.className = `chat-message ${sender}-msg`;
            msgDiv.innerHTML = `<div class="msg-bubble">${escapeHtml(text)}</div>`;
            chatbotBody.appendChild(msgDiv);
            scrollToBottom();
        }

        function showTypingIndicator() {
            if (document.getElementById("chatbotTyping")) return;
            const typingDiv = document.createElement("div");
            typingDiv.id = "chatbotTyping";
            typingDiv.className = "chat-message bot-msg";
            typingDiv.innerHTML = `
                <div class="msg-bubble typing-indicator">
                    <span class="typing-dot"></span>
                    <span class="typing-dot"></span>
                    <span class="typing-dot"></span>
                </div>
            `;
            chatbotBody.appendChild(typingDiv);
            scrollToBottom();
        }

        function removeTypingIndicator() {
            const indicator = document.getElementById("chatbotTyping");
            if (indicator) {
                indicator.remove();
            }
        }

        function scrollToBottom() {
            chatbotBody.scrollTop = chatbotBody.scrollHeight;
        }

        function saveToHistory(text, sender) {
            let history = JSON.parse(sessionStorage.getItem("chatHistory")) || [];
            history.push({ text: text, sender: sender });
            sessionStorage.setItem("chatHistory", JSON.stringify(history));
        }

        function restoreChatHistory() {
            const history = JSON.parse(sessionStorage.getItem("chatHistory"));
            if (history && history.length > 0) {
                // Clear default message if history exists
                chatbotBody.innerHTML = "";
                history.forEach(item => {
                    appendMessage(item.text, item.sender);
                });
            }
        }

        function escapeHtml(text) {
            let escaped = text
                .replace(/&/g, "&amp;")
                .replace(/</g, "&lt;")
                .replace(/>/g, "&gt;")
                .replace(/"/g, "&quot;")
                .replace(/'/g, "&#039;");
                
            escaped = escaped.replace(/\*\*(.*?)\*\*/g, '<strong>$1</strong>');
            escaped = escaped.replace(/\*(.*?)\*/g, '<em>$1</em>');
            escaped = escaped.replace(/\n/g, '<br/>');
            return escaped;
        }
    }
});
