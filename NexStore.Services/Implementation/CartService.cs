using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Stripe;
using Stripe.Checkout;
using NexStore.DataAccess.Data;
using NexStore.Entities.Models;
using NexStore.Entities.Repositories;
using NexStore.Entities.ViewModels;
using NexStore.Services.Interfaces;
using NexStore.Utilities;

namespace NexStore.Services.Implementation
{
    public class CartService : ICartService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<CartService> _logger;
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext? _context;

        public CartService(IUnitOfWork unitOfWork, ILogger<CartService> logger, IConfiguration configuration, ApplicationDbContext? context = null)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _configuration = configuration;
            _context = context;
        }

        public ShoppingCartVM GetCartViewModel(string userId)
        {
            var vm = new ShoppingCartVM()
            {
                // FIX 11: renamed Includeword → includeWord, GetFirstorDefault → GetFirstOrDefault
                CartsList = _unitOfWork.ShoppingCart.GetAll(u => u.ApplicationUserId == userId, includeWord: "Product"),
                OrderHeader = new OrderHeader()
            };
            CalculateTotalPrice(vm);
            return vm;
        }

        public ShoppingCartVM GetSummaryViewModel(string userId)
            => GetSummaryViewModel(userId, null);

        public ShoppingCartVM GetSummaryViewModel(string userId, string? couponCode)
        {
            var vm = GetCartViewModel(userId);
            vm.Subtotal = vm.OrderHeader.TotalPrice;
            ApplyCoupon(vm, couponCode);
            // FIX 11: renamed GetFirstorDefault → GetFirstOrDefault
            var user = _unitOfWork.ApplicationUser.GetFirstOrDefault(x => x.Id == userId);

            if (user != null)
            {
                vm.OrderHeader.ApplicationUser = user;
                vm.OrderHeader.Name = user.Name ?? string.Empty;
                vm.OrderHeader.Address = user.Address ?? string.Empty;
                vm.OrderHeader.City = user.City ?? string.Empty;
                vm.OrderHeader.PhoneNumber = user.PhoneNumber ?? string.Empty;
            }
            else
            {
                vm.OrderHeader.Name = string.Empty;
                vm.OrderHeader.Address = string.Empty;
                vm.OrderHeader.City = string.Empty;
                vm.OrderHeader.PhoneNumber = string.Empty;
            }

            return vm;
        }

        public CouponValidationResult ValidateCoupon(string? code, decimal subtotal)
        {
            if (_context == null || string.IsNullOrWhiteSpace(code))
                return new CouponValidationResult(false, "Enter a coupon code.");

            var normalizedCode = code.Trim().ToUpperInvariant();
            var coupon = _context.Coupons.AsNoTracking()
                .FirstOrDefault(item => item.Code == normalizedCode);
            if (coupon == null || !coupon.IsActive)
                return new CouponValidationResult(false, "This coupon is invalid or inactive.");

            var now = DateTimeOffset.UtcNow;
            if (coupon.StartsAt > now || (coupon.EndsAt.HasValue && coupon.EndsAt.Value < now))
                return new CouponValidationResult(false, "This coupon is outside its validity period.");
            if (subtotal < coupon.MinimumOrderAmount)
                return new CouponValidationResult(false, $"This coupon requires a minimum order of {coupon.MinimumOrderAmount:c}.");
            if (coupon.DiscountValue <= 0 ||
                (coupon.DiscountType == CouponDiscountTypes.Percentage && coupon.DiscountValue > 100) ||
                (coupon.DiscountType != CouponDiscountTypes.Percentage && coupon.DiscountType != CouponDiscountTypes.Fixed))
                return new CouponValidationResult(false, "This coupon has an invalid discount configuration.");

            var discount = coupon.DiscountType == CouponDiscountTypes.Percentage
                ? decimal.Round(subtotal * coupon.DiscountValue / 100m, 2, MidpointRounding.AwayFromZero)
                : Math.Min(subtotal, coupon.DiscountValue);
            if (discount <= 0)
                return new CouponValidationResult(false, "This coupon does not apply to the current cart.");

            return new CouponValidationResult(true, "Coupon applied successfully.", normalizedCode, discount);
        }

        private void ApplyCoupon(ShoppingCartVM vm, string? code)
        {
            vm.Subtotal = vm.OrderHeader.TotalPrice;
            vm.CouponCode = string.IsNullOrWhiteSpace(code) ? null : code.Trim();
            var result = ValidateCoupon(code, vm.Subtotal);
            vm.CouponMessage = result.Message;
            if (!result.IsValid) return;

            vm.CouponCode = result.Code;
            vm.DiscountAmount = result.DiscountAmount;
            vm.OrderHeader.CouponCode = result.Code;
            vm.OrderHeader.DiscountAmount = result.DiscountAmount;
            vm.OrderHeader.TotalPrice = vm.Subtotal - result.DiscountAmount;
        }

        // FIX 3: Wrap entire checkout flow in a DB transaction.
        // Before this fix, three separate Complete() calls meant a crash between saves
        // could leave a partially-created order (header saved but no SessionId) stuck forever.
        // Now the entire operation (OrderHeader + OrderDetails + SessionId) commits atomically.
        public async Task<Session> CreateStripeSessionAsync(
            ShoppingCartVM vm, string userId, string domain,
            string? successUrl = null, string? cancelUrl = null)
        {
            // Re-fetch cart from DB to ensure fresh, authoritative data with Product included
            vm.CartsList = _unitOfWork.ShoppingCart.GetAll(u => u.ApplicationUserId == userId, includeWord: "Product");

            if (!vm.CartsList.Any())
                throw new InvalidOperationException("Cannot checkout with an empty cart.");
            if (vm.CartsList.Any(item => !item.Product.IsApproved))
                throw new InvalidOperationException("One or more products in your cart are no longer available.");

            // Begin an explicit EF Core database transaction
            await using var transaction = await _unitOfWork.BeginTransactionAsync();
            Session? createdSession = null;
            try
            {
                await ReserveStockAsync(vm.CartsList);
                // Step 1 — Persist OrderHeader
                vm.OrderHeader.OrderStatus = SD.Pending;
                vm.OrderHeader.PaymentStatus = SD.Pending;
                vm.OrderHeader.OrderDate = DateTimeOffset.UtcNow;
                vm.OrderHeader.ApplicationUserId = userId;
                vm.OrderHeader.StockReservationStatus = SD.StockReservationReserved;
                vm.OrderHeader.StockReservationExpiresAt = DateTimeOffset.UtcNow.AddHours(2);
                CalculateTotalPrice(vm);
                if (!string.IsNullOrWhiteSpace(vm.CouponCode) && !ValidateCoupon(vm.CouponCode, vm.OrderHeader.TotalPrice).IsValid)
                    throw new InvalidOperationException("The applied coupon is no longer valid. Please apply another coupon or remove it.");
                ApplyCoupon(vm, vm.CouponCode);

                _unitOfWork.OrderHeader.Add(vm.OrderHeader);
                await _unitOfWork.CompleteAsync(); // OrderHeader.Id is now set by EF

                // Step 2 — Persist OrderDetails
                foreach (var item in vm.CartsList)
                {
                    var detail = new OrderDetail
                    {
                        ProductId = item.ProductId,
                        OrderHeaderId = vm.OrderHeader.Id,
                        Price = item.Product.Price,
                        Count = item.Count
                    };
                    _unitOfWork.OrderDetail.Add(detail);
                }
                await _unitOfWork.CompleteAsync();

                // Step 3 — Create Stripe session (external call — outside DB but inside transaction scope)
                var finalSuccessUrl = BuildUrl(successUrl, vm.OrderHeader.Id, domain, "customer/cart/orderconfirmation");
                var finalCancelUrl = !string.IsNullOrEmpty(cancelUrl)
                    ? AppendQueryParameter(cancelUrl, "orderId", vm.OrderHeader.Id.ToString())
                    : domain + $"customer/cart/cancelcheckout?id={vm.OrderHeader.Id}";

                var options = new SessionCreateOptions
                {
                    LineItems = vm.CartsList.Select(item => new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            UnitAmount = (long)(item.Product.Price * 100),
                            Currency = SD.StripeCurrency,
                            ProductData = new SessionLineItemPriceDataProductDataOptions { Name = item.Product.Name }
                        },
                        Quantity = item.Count,
                    }).ToList(),
                    Mode = "payment",
                    SuccessUrl = finalSuccessUrl,
                    CancelUrl = finalCancelUrl,
                    ExpiresAt = vm.OrderHeader.StockReservationExpiresAt.Value.UtcDateTime,
                };

                if (vm.OrderHeader.DiscountAmount > 0)
                {
                    var stripeCoupon = new Stripe.CouponService().Create(new Stripe.CouponCreateOptions
                    {
                        AmountOff = (long)decimal.Round(vm.OrderHeader.DiscountAmount * 100m, 0, MidpointRounding.AwayFromZero),
                        Currency = SD.StripeCurrency,
                        Duration = "once",
                        MaxRedemptions = 1,
                        Name = $"{vm.OrderHeader.CouponCode} - Order {vm.OrderHeader.Id}",
                        Metadata = new Dictionary<string, string> { ["orderId"] = vm.OrderHeader.Id.ToString() }
                    });
                    options.Discounts = new List<SessionDiscountOptions> { new() { Coupon = stripeCoupon.Id } };
                }

                Session session;
                try
                {
                    var sessionService = new SessionService();
                    session = sessionService.Create(options);
                    createdSession = session;
                }
                catch (StripeException ex)
                {
                    _logger.LogError(ex, "Stripe session creation failed for user {UserId}: {Message}", userId, ex.Message);
                    throw new InvalidOperationException(
                        $"Payment gateway error: {ex.StripeError?.Message ?? ex.Message}", ex);
                }

                // Step 4 — Persist SessionId (final save before commit)
                vm.OrderHeader.SessionId = session.Id;
                await _unitOfWork.CompleteAsync();

                // All three saves succeeded — commit the transaction atomically
                await transaction.CommitAsync();

                _logger.LogInformation("Checkout completed. OrderId={OrderId}, SessionId={SessionId}", vm.OrderHeader.Id, session.Id);
                return session;
            }
            catch
            {
                if (createdSession != null)
                {
                    try
                    {
                        await new SessionService().ExpireAsync(createdSession.Id);
                    }
                    catch (StripeException ex)
                    {
                        _logger.LogWarning(ex, "Could not expire abandoned Stripe session {SessionId} after checkout failed.", createdSession.Id);
                    }
                }
                // Transaction rolls back automatically on disposal when CommitAsync was not called,
                // but we log the event explicitly for observability.
                _logger.LogWarning("Checkout transaction rolled back for user {UserId}.", userId);
                throw;
            }
        }

        // Keep synchronous overload for backward compat with MVC CartController
        public Session CreateStripeSession(ShoppingCartVM vm, string userId, string domain,
            string? successUrl = null, string? cancelUrl = null)
        {
            return CreateStripeSessionAsync(vm, userId, domain, successUrl, cancelUrl)
                .GetAwaiter().GetResult();
        }

        public void ConfirmOrderPayment(int orderId, string userId)
        {
            // FIX 11: renamed GetFirstorDefault → GetFirstOrDefault
            var orderHeader = _unitOfWork.OrderHeader.GetFirstOrDefault(u => u.Id == orderId);
            if (orderHeader == null || orderHeader.ApplicationUserId != userId) return;

            var sessionId = orderHeader.SessionId;
            if (string.IsNullOrEmpty(sessionId)) return;

            var service = new SessionService();
            var session = service.Get(sessionId);

            if (session.PaymentStatus?.ToLower() == "paid")
            {
                if (orderHeader.StockReservationStatus == SD.StockReservationReserved)
                {
                    if (!CommitStockReservationAsync(orderId, userId, session.PaymentIntentId).GetAwaiter().GetResult()) return;
                    orderHeader.StockReservationStatus = SD.StockReservationCommitted;
                    orderHeader.StockReservationExpiresAt = null;
                    orderHeader.OrderStatus = SD.Approve;
                    orderHeader.PaymentStatus = SD.Approve;
                    orderHeader.PaymentIntentId = session.PaymentIntentId;
                }
                else if (orderHeader.StockReservationStatus == SD.StockReservationNone)
                {
                    // Legacy orders created before stock reservations retain their previous payment flow.
                    _unitOfWork.OrderHeader.UpdateStatus(orderId, SD.Approve, SD.Approve);
                    orderHeader.PaymentIntentId = session.PaymentIntentId;
                    _unitOfWork.Complete();
                }
                else return;

                var carts = _unitOfWork.ShoppingCart
                    .GetAll(u => u.ApplicationUserId == orderHeader.ApplicationUserId).ToList();
                _unitOfWork.ShoppingCart.RemoveRange(carts);
                _unitOfWork.Complete();
            }
        }

        // FIX 6: These methods now fully encapsulate ownership validation inside the service.
        // Controllers no longer need to inject IUnitOfWork to do the pre-check.

        public int IncrementItem(int cartId, string userId)
        {
            var cart = _unitOfWork.ShoppingCart.GetFirstOrDefault(x => x.Id == cartId, includeWord: "Product");
            if (cart == null || cart.ApplicationUserId != userId) return 0;
            if (cart.Product == null || !cart.Product.IsApproved || cart.Count >= cart.Product.StockQuantity) return 0;
            _unitOfWork.ShoppingCart.IncreaseCount(cart, 1);
            _unitOfWork.Complete();
            return cart.Count;
        }

        public int DecrementItem(int cartId, string userId)
        {
            var cart = _unitOfWork.ShoppingCart.GetFirstOrDefault(x => x.Id == cartId);
            if (cart == null || cart.ApplicationUserId != userId) return 0;
            if (cart.Count <= 1)
            {
                _unitOfWork.ShoppingCart.Remove(cart);
                _unitOfWork.Complete();
                return 0;
            }
            _unitOfWork.ShoppingCart.DecreaseCount(cart, 1);
            _unitOfWork.Complete();
            return cart.Count;
        }

        public int RemoveItem(int cartId, string userId)
        {
            var cart = _unitOfWork.ShoppingCart.GetFirstOrDefault(x => x.Id == cartId);
            if (cart == null || cart.ApplicationUserId != userId) return 0;
            var cartUserId = cart.ApplicationUserId;
            _unitOfWork.ShoppingCart.Remove(cart);
            _unitOfWork.Complete();
            // FIX 9: Use Count() on the repo (no in-memory materialization)
            return _unitOfWork.ShoppingCart.Count(x => x.ApplicationUserId == cartUserId);
        }

        // FIX 6: New method to validate product exists before adding to cart.
        // Returns false when the product doesn't exist (prevents FK violation).
        public bool AddToCart(string userId, int productId, int count)
        {
            if (count <= 0) return false;

            var product = _unitOfWork.Product.GetFirstOrDefault(p => p.Id == productId);
            if (product == null || !product.IsApproved) return false;

            var existing = _unitOfWork.ShoppingCart.GetFirstOrDefault(
                u => u.ApplicationUserId == userId && u.ProductId == productId);

            if (existing != null && existing.Count + count > product.StockQuantity) return false;
            if (existing == null && count > product.StockQuantity) return false;

            if (existing == null)
            {
                _unitOfWork.ShoppingCart.Add(new ShoppingCart
                {
                    ProductId = productId,
                    Count = count,
                    ApplicationUserId = userId
                });
            }
            else
            {
                _unitOfWork.ShoppingCart.IncreaseCount(existing, count);
            }
            _unitOfWork.Complete();
            return true;
        }

        // --- Dev Bypass Helpers ---

        public string GetStripePublishableKey()
            => _configuration["stripe:publishablekey"] ?? string.Empty;

        public int CreateOrderWithoutPayment(ShoppingCartVM vm, string userId)
        {
            vm.CartsList = _unitOfWork.ShoppingCart.GetAll(u => u.ApplicationUserId == userId, includeWord: "Product");
            if (!vm.CartsList.Any()) throw new InvalidOperationException("Cart is empty.");
            if (vm.CartsList.Any(item => item.Product == null || !item.Product.IsApproved))
                throw new InvalidOperationException("Your cart contains a product that is no longer available.");

            using var transaction = _context!.Database.BeginTransaction();
            ReserveStockAsync(vm.CartsList).GetAwaiter().GetResult();

            vm.OrderHeader.OrderStatus = SD.Approve;
            vm.OrderHeader.PaymentStatus = SD.Approve;
            vm.OrderHeader.OrderDate = DateTimeOffset.UtcNow;
            vm.OrderHeader.ApplicationUserId = userId;
            vm.OrderHeader.StockReservationStatus = SD.StockReservationCommitted;
            vm.OrderHeader.SessionId = "DEV_BYPASS_" + Guid.NewGuid().ToString("N")[..8];
            CalculateTotalPrice(vm);
            if (!string.IsNullOrWhiteSpace(vm.CouponCode) && !ValidateCoupon(vm.CouponCode, vm.OrderHeader.TotalPrice).IsValid)
                throw new InvalidOperationException("The applied coupon is no longer valid. Please apply another coupon or remove it.");
            ApplyCoupon(vm, vm.CouponCode);

            _unitOfWork.OrderHeader.Add(vm.OrderHeader);
            _unitOfWork.Complete();

            foreach (var item in vm.CartsList)
            {
                _unitOfWork.OrderDetail.Add(new NexStore.Entities.Models.OrderDetail
                {
                    ProductId = item.ProductId,
                    OrderHeaderId = vm.OrderHeader.Id,
                    Price = item.Product.Price,
                    Count = item.Count
                });
            }

            // Clear the cart
            _unitOfWork.ShoppingCart.RemoveRange(vm.CartsList.ToList());
            _unitOfWork.Complete();

            transaction.Commit();

            return vm.OrderHeader.Id;
        }

        public async Task<bool> CancelPendingOrderAsync(int orderId, string userId)
        {
            if (_context == null) throw new InvalidOperationException("Inventory context is unavailable.");
            var order = await _context.OrderHeaders.AsNoTracking()
                .Where(item => item.Id == orderId && item.ApplicationUserId == userId &&
                    item.StockReservationStatus == SD.StockReservationReserved)
                .Select(item => new { item.Id, item.SessionId })
                .FirstOrDefaultAsync();
            if (order == null) return false;

            if (!string.IsNullOrWhiteSpace(order.SessionId))
            {
                var stripe = new SessionService();
                var session = await stripe.GetAsync(order.SessionId);
                if (session.PaymentStatus?.Equals("paid", StringComparison.OrdinalIgnoreCase) == true)
                    return false;
                if (session.Status == "open")
                    await stripe.ExpireAsync(order.SessionId);
                else if (session.Status == "complete")
                {
                    if (string.IsNullOrWhiteSpace(session.PaymentIntentId)) return false;
                    var intent = await new PaymentIntentService().GetAsync(session.PaymentIntentId);
                    if (intent.Status is not ("canceled" or "requires_payment_method")) return false;
                }
            }

            return await ReleaseReservationAsync(orderId, userId);
        }

        public async Task<int> ReleaseExpiredStockReservationsAsync()
        {
            if (_context == null) return 0;
            var now = DateTimeOffset.UtcNow;
            var expiredOrderIds = await _context.OrderHeaders.AsNoTracking()
                .Where(order => order.StockReservationStatus == SD.StockReservationReserved &&
                    order.StockReservationExpiresAt <= now)
                .Select(order => order.Id)
                .ToListAsync();

            var processed = 0;
            foreach (var orderId in expiredOrderIds)
            {
                try
                {
                    var order = await _context.OrderHeaders.AsNoTracking()
                        .Where(item => item.Id == orderId)
                        .Select(item => new { item.SessionId })
                        .FirstOrDefaultAsync();
                    if (order?.SessionId is { Length: > 0 } sessionId)
                    {
                        var stripe = new SessionService();
                        var session = await stripe.GetAsync(sessionId);
                        if (session.Status == "open")
                            await stripe.ExpireAsync(sessionId);
                        else if (session.PaymentStatus?.Equals("paid", StringComparison.OrdinalIgnoreCase) == true)
                        {
                            if (await CommitStockReservationAsync(orderId, null, session.PaymentIntentId)) processed++;
                            continue;
                        }
                        else if (session.Status == "complete")
                        {
                            if (string.IsNullOrWhiteSpace(session.PaymentIntentId)) continue;
                            var intent = await new PaymentIntentService().GetAsync(session.PaymentIntentId);
                            if (intent.Status == "succeeded")
                            {
                                if (await CommitStockReservationAsync(orderId, null, intent.Id)) processed++;
                                continue;
                            }
                            if (intent.Status is not ("canceled" or "requires_payment_method")) continue;
                        }
                    }

                    if (await ReleaseReservationAsync(orderId, null)) processed++;
                }
                catch (StripeException ex)
                {
                    _logger.LogWarning(ex, "Could not verify expiration for stock reservation on order {OrderId}.", orderId);
                }
            }

            return processed;
        }

        private async Task<bool> CommitStockReservationAsync(int orderId, string? userId, string? paymentIntentId)
        {
            if (_context == null) return false;
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var order = await _context.OrderHeaders
                .Where(item => item.Id == orderId && item.StockReservationStatus == SD.StockReservationReserved &&
                    (userId == null || item.ApplicationUserId == userId))
                .Select(item => new { item.ApplicationUserId })
                .FirstOrDefaultAsync();
            if (order == null) return false;

            var committed = await _context.OrderHeaders
                .Where(item => item.Id == orderId && item.StockReservationStatus == SD.StockReservationReserved &&
                    (userId == null || item.ApplicationUserId == userId))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.StockReservationStatus, SD.StockReservationCommitted)
                    .SetProperty(item => item.StockReservationExpiresAt, (DateTimeOffset?)null)
                    .SetProperty(item => item.OrderStatus, SD.Approve)
                    .SetProperty(item => item.PaymentStatus, SD.Approve)
                    .SetProperty(item => item.PaymentDate, DateTimeOffset.UtcNow)
                    .SetProperty(item => item.PaymentIntentId, paymentIntentId));
            if (committed == 0) return false;

            await _context.ShoppingCarts
                .Where(cart => cart.ApplicationUserId == order.ApplicationUserId)
                .ExecuteDeleteAsync();
            await transaction.CommitAsync();
            return true;
        }

        private async Task<bool> ReleaseReservationAsync(int orderId, string? userId)
        {
            if (_context == null) return false;
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var order = await _context.OrderHeaders
                .Where(item => item.Id == orderId && item.StockReservationStatus == SD.StockReservationReserved &&
                    (userId == null || item.ApplicationUserId == userId))
                .Select(item => new { item.Id })
                .FirstOrDefaultAsync();
            if (order == null) return false;

            var details = await _context.OrderDetails.AsNoTracking()
                .Where(detail => detail.OrderHeaderId == orderId)
                .Select(detail => new { detail.ProductId, detail.Count })
                .ToListAsync();

            var transitioned = await _context.OrderHeaders
                .Where(item => item.Id == orderId && item.StockReservationStatus == SD.StockReservationReserved &&
                    (userId == null || item.ApplicationUserId == userId))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.StockReservationStatus, SD.StockReservationReleased)
                    .SetProperty(item => item.StockReservationExpiresAt, (DateTimeOffset?)null)
                    .SetProperty(item => item.OrderStatus, SD.Cancelled)
                    .SetProperty(item => item.PaymentStatus, SD.Cancelled));
            if (transitioned == 0) return false;

            foreach (var detail in details)
            {
                await _context.Products
                    .Where(product => product.Id == detail.ProductId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(
                        product => product.StockQuantity,
                        product => product.StockQuantity + detail.Count));
            }

            await transaction.CommitAsync();
            return true;
        }

        private async Task ReserveStockAsync(IEnumerable<ShoppingCart> cartItems)
        {
            if (_context == null) throw new InvalidOperationException("Inventory context is unavailable.");
            foreach (var item in cartItems)
            {
                if (item.Count <= 0)
                    throw new InvalidOperationException("Product quantities must be positive.");
                var reserved = await _context.Products
                    .Where(product => product.Id == item.ProductId && product.IsApproved &&
                        product.StockQuantity >= item.Count)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(
                        product => product.StockQuantity,
                        product => product.StockQuantity - item.Count));
                if (reserved != 1)
                    throw new InvalidOperationException($"Not enough stock is available for {item.Product?.Name ?? "a product"}.");
            }
        }

        private static string AppendQueryParameter(string url, string name, string value) =>
            $"{url}{(url.Contains('?') ? "&" : "?")}{Uri.EscapeDataString(name)}={Uri.EscapeDataString(value)}";

        private static void CalculateTotalPrice(ShoppingCartVM vm)
        {
            vm.OrderHeader.TotalPrice = 0; // Reset before summing to prevent double-counting
            foreach (var item in vm.CartsList)
            {
                vm.OrderHeader.TotalPrice += item.Count * item.Product.Price;
            }
        }

        private static string BuildUrl(string? customUrl, int orderId, string domain, string defaultPath)
        {
            if (string.IsNullOrEmpty(customUrl))
                return $"{domain}{defaultPath}?id={orderId}";

            return customUrl.Contains("{id}")
                ? customUrl.Replace("{id}", orderId.ToString())
                : customUrl + (customUrl.Contains('?') ? "&" : "?") + $"id={orderId}";
        }
    }
}
