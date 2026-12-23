namespace NexStore.Services.Interfaces;

public interface IOrderNotificationService
{
    Task NotifyPaymentConfirmedAsync(int orderId);
    Task NotifyStatusChangedAsync(int orderId);
}
