using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Stripe;
using NexStore.DataAccess.Data;
using NexStore.Entities.Models;
using NexStore.Entities.Repositories;
using NexStore.Entities.ViewModels;
using NexStore.Services.Interfaces;
using NexStore.Utilities;

namespace NexStore.Services.Implementation
{
    public class OrderService : IOrderService
    {
        private readonly IUnitOfWork _unitOfWork;

        // FIX 5: Inject ILogger so Stripe errors are visible in application logs
        private readonly ILogger<OrderService> _logger;
        private readonly ApplicationDbContext? _context;

        public OrderService(IUnitOfWork unitOfWork, ILogger<OrderService> logger, ApplicationDbContext? context = null)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
            _context = context;
        }

        public IEnumerable<OrderHeader> GetAllOrders()
        {
            return _unitOfWork.OrderHeader.GetAll(includeWord: "ApplicationUser");
        }

        public OrderVM GetOrderDetails(int orderId)
        {
            return new OrderVM()
            {
                OrderHeader = _unitOfWork.OrderHeader.GetFirstOrDefault(u => u.Id == orderId, includeWord: "ApplicationUser"),
                OrderDetails = _unitOfWork.OrderDetail.GetAll(x => x.OrderHeaderId == orderId, includeWord: "Product")
            };
        }

        public void UpdateOrderDetails(OrderHeader orderHeader)
        {
            if (orderHeader == null) return;
            var orderInDb = _unitOfWork.OrderHeader.GetFirstOrDefault(u => u.Id == orderHeader.Id);
            if (orderInDb == null) return;

            orderInDb.Name = orderHeader.Name;
            orderInDb.PhoneNumber = orderHeader.PhoneNumber;
            orderInDb.Address = orderHeader.Address;
            orderInDb.City = orderHeader.City;

            if (orderHeader.Carrier != null) orderInDb.Carrier = orderHeader.Carrier;
            if (orderHeader.TrackingNumber != null) orderInDb.TrackingNumber = orderHeader.TrackingNumber;

            _unitOfWork.OrderHeader.Update(orderInDb);
            _unitOfWork.Complete();
        }

        public void UpdateStatus(int orderId, string orderStatus, string? paymentStatus = null)
        {
            _unitOfWork.OrderHeader.UpdateStatus(orderId, orderStatus, paymentStatus);
            _unitOfWork.Complete();
        }

        public void ShipOrder(OrderHeader orderHeader)
        {
            if (orderHeader == null) return;
            var orderInDb = _unitOfWork.OrderHeader.GetFirstOrDefault(u => u.Id == orderHeader.Id);
            if (orderInDb == null) return;

            orderInDb.TrackingNumber = orderHeader.TrackingNumber;
            orderInDb.Carrier = orderHeader.Carrier;
            orderInDb.OrderStatus = SD.Shipped;
            orderInDb.ShippingDate = DateTimeOffset.UtcNow;

            _unitOfWork.OrderHeader.Update(orderInDb);
            _unitOfWork.Complete();
        }

        public void CancelOrder(int orderId)
        {
            var orderInDb = _unitOfWork.OrderHeader.GetFirstOrDefault(u => u.Id == orderId);
            if (orderInDb == null) return;
            if (orderInDb.OrderStatus == SD.Cancelled || orderInDb.PaymentStatus == SD.Refund) return;

            var isDevelopmentBypass = orderInDb.SessionId?.StartsWith("DEV_BYPASS_", StringComparison.Ordinal) == true;
            if (orderInDb.PaymentStatus == SD.Approve && !isDevelopmentBypass)
            {
                if (string.IsNullOrWhiteSpace(orderInDb.PaymentIntentId))
                    throw new InvalidOperationException("The payment reference is missing, so an automatic refund cannot be issued. Contact support.");

                // FIX 5: Wrap Stripe refund in try/catch.
                // Previously the order was marked as refunded even if Stripe returned an error.
                // Now we only update the DB status AFTER the Stripe call succeeds.
                try
                {
                    var options = new RefundCreateOptions
                    {
                        Reason = RefundReasons.RequestedByCustomer,
                        PaymentIntent = orderInDb.PaymentIntentId
                    };
                    var service = new RefundService();
                    service.Create(options); // Throws StripeException on failure

                    _logger.LogInformation("Order {OrderId} refunded successfully via Stripe.", orderId);
                }
                catch (StripeException ex)
                {
                    // Log the Stripe error and rethrow so the controller can surface it to the admin
                    _logger.LogError(ex, "Stripe refund failed for Order {OrderId}: {Message}", orderId, ex.Message);
                    throw new InvalidOperationException(
                        $"Stripe refund failed: {ex.StripeError?.Message ?? ex.Message}", ex);
                }
            }

            var paymentStatus = orderInDb.PaymentStatus == SD.Approve && !isDevelopmentBypass ? SD.Refund : SD.Cancelled;
            if (_context != null)
            {
                using var transaction = _context.Database.BeginTransaction();
                var restockableStates = new[] { SD.StockReservationReserved, SD.StockReservationCommitted };
                var details = _context.OrderDetails.AsNoTracking()
                    .Where(detail => detail.OrderHeaderId == orderId)
                    .Select(detail => new { detail.ProductId, detail.Count })
                    .ToList();
                var restock = _context.OrderHeaders
                    .Where(order => order.Id == orderId && restockableStates.Contains(order.StockReservationStatus))
                    .ExecuteUpdate(setters => setters
                        .SetProperty(order => order.StockReservationStatus, SD.StockReservationReleased)
                        .SetProperty(order => order.StockReservationExpiresAt, (DateTimeOffset?)null));

                if (restock > 0)
                {
                    foreach (var detail in details)
                    {
                        _context.Products
                            .Where(product => product.Id == detail.ProductId)
                            .ExecuteUpdate(setters => setters.SetProperty(
                                product => product.StockQuantity,
                                product => product.StockQuantity + detail.Count));
                    }
                    orderInDb.StockReservationStatus = SD.StockReservationReleased;
                    orderInDb.StockReservationExpiresAt = null;
                }

                orderInDb.OrderStatus = SD.Cancelled;
                orderInDb.PaymentStatus = paymentStatus;
                orderInDb.PaymentDate = DateTimeOffset.UtcNow;
                _unitOfWork.Complete();
                transaction.Commit();
            }
            else
            {
                _unitOfWork.OrderHeader.UpdateStatus(orderId, SD.Cancelled, paymentStatus);
                _unitOfWork.Complete();
            }
        }

        public void DeleteOrder(int orderId)
        {
            var orderHeader = _unitOfWork.OrderHeader.GetFirstOrDefault(u => u.Id == orderId);
            if (orderHeader == null) return;

            if (orderHeader.StockReservationStatus is SD.StockReservationReserved or SD.StockReservationCommitted)
                CancelOrder(orderId);

            var orderDetails = _unitOfWork.OrderDetail.GetAll(u => u.OrderHeaderId == orderId).ToList();
            _unitOfWork.OrderDetail.RemoveRange(orderDetails);
            _unitOfWork.OrderHeader.Remove(orderHeader);
            _unitOfWork.Complete();
        }

        public IEnumerable<OrderHeader> GetUserOrders(string userId)
        {
            // FIX 11 (H-5): Push ORDER BY to the database level via the orderBy parameter
            return _unitOfWork.OrderHeader.GetAll(
                u => u.ApplicationUserId == userId,
                orderBy: q => q.OrderByDescending(o => o.OrderDate));
        }

        // FIX 6: Used by the API OrdersController so it doesn't need IUnitOfWork
        public IEnumerable<OrderHeader> GetUserOrdersSorted(string userId)
            => GetUserOrders(userId);
    }
}
