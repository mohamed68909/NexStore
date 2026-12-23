using System.ComponentModel.DataAnnotations;

namespace NexStore.Entities.Models;

public class Coupon
{
    public int Id { get; set; }

    [Required, MaxLength(40)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string DiscountType { get; set; } = CouponDiscountTypes.Percentage;

    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal DiscountValue { get; set; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal MinimumOrderAmount { get; set; }

    public DateTimeOffset StartsAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? EndsAt { get; set; }
    public bool IsActive { get; set; } = true;
}

public static class CouponDiscountTypes
{
    public const string Percentage = "Percentage";
    public const string Fixed = "Fixed";
}
