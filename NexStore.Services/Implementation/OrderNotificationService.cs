using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NexStore.DataAccess.Data;
using NexStore.Services.Interfaces;
using NexStore.Utilities;

namespace NexStore.Services.Implementation;

public sealed class OrderNotificationService : IOrderNotificationService
{
    private readonly ApplicationDbContext _context;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<OrderNotificationService> _logger;

    public OrderNotificationService(
        ApplicationDbContext context,
        IEmailSender emailSender,
        ILogger<OrderNotificationService> logger)
    {
        _context = context;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task NotifyPaymentConfirmedAsync(int orderId)
    {
        var order = await _context.OrderHeaders
            .Include(item => item.ApplicationUser)
            .FirstOrDefaultAsync(item => item.Id == orderId);
        if (order == null || order.PaymentStatus != SD.Approve ||
            order.PaymentConfirmationEmailSentAt.HasValue ||
            string.IsNullOrWhiteSpace(order.ApplicationUser?.Email)) return;

        var body = $"<p>Hello {HtmlEncoder.Default.Encode(order.Name)},</p>" +
                   $"<p>Payment for order <strong>#{order.Id}</strong> has been confirmed.</p>" +
                   $"<p>Order total: <strong>{order.TotalPrice:c}</strong></p>" +
                   "<p>We will notify you when your order moves to the next stage.</p>";
        try
        {
            await _emailSender.SendEmailAsync(order.ApplicationUser!.Email!, "NexStore - Payment confirmed", body);
            order.PaymentConfirmationEmailSentAt = DateTimeOffset.UtcNow;
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not send payment confirmation email for order {OrderId}.", orderId);
        }
    }

    public async Task NotifyStatusChangedAsync(int orderId)
    {
        var order = await _context.OrderHeaders
            .Include(item => item.ApplicationUser)
            .FirstOrDefaultAsync(item => item.Id == orderId);
        if (order == null || string.IsNullOrWhiteSpace(order.ApplicationUser?.Email) ||
            order.OrderStatus == order.LastStatusNotificationSentFor) return;

        var title = order.OrderStatus switch
        {
            SD.Processing => "Your order is being prepared",
            SD.Shipped => "Your order has shipped",
            SD.Cancelled when order.PaymentStatus == SD.Refund => "Your order was cancelled and refunded",
            SD.Cancelled => "Your order was cancelled",
            _ => null
        };
        if (title == null) return;

        var body = $"<p>Hello {HtmlEncoder.Default.Encode(order.Name)},</p>" +
                   $"<p>{HtmlEncoder.Default.Encode(title)} (order <strong>#{order.Id}</strong>).</p>";
        if (order.OrderStatus == SD.Shipped)
        {
            if (!string.IsNullOrWhiteSpace(order.Carrier))
                body += $"<p>Carrier: {HtmlEncoder.Default.Encode(order.Carrier)}</p>";
            if (!string.IsNullOrWhiteSpace(order.TrackingNumber))
                body += $"<p>Tracking number: {HtmlEncoder.Default.Encode(order.TrackingNumber)}</p>";
        }
        if (order.PaymentStatus == SD.Refund)
            body += "<p>The refund has been submitted to the payment provider. Posting time depends on your bank.</p>";

        try
        {
            await _emailSender.SendEmailAsync(order.ApplicationUser!.Email!, $"NexStore - {title}", body);
            order.LastStatusNotificationSentFor = order.OrderStatus;
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not send status email for order {OrderId} at status {Status}.", orderId, order.OrderStatus);
        }
    }
}
