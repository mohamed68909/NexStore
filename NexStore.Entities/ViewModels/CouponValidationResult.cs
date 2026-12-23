namespace NexStore.Entities.ViewModels;

public sealed record CouponValidationResult(bool IsValid, string Message, string? Code = null, decimal DiscountAmount = 0);
