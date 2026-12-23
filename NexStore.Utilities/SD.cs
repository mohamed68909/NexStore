
namespace NexStore.Utilities
{
    public static class SD
    {
        // Roles
        public const string AdminRole = "Admin";
        public const string EditorRole = "Editor";
        public const string CustomerRole = "Customer";
        public const string SellerRole = "Seller";

        // Seller onboarding states
        public const string SellerPending = "Pending";
        public const string SellerApproved = "Approved";
        public const string SellerRejected = "Rejected";

        // Customer product review states
        public const string ReviewPending = "Pending";
        public const string ReviewApproved = "Approved";
        public const string ReviewRejected = "Rejected";

        // One-time password purposes
        public const string EmailConfirmationOtp = "EmailConfirmation";
        public const string LoginOtp = "Login";

        // Order statuses
        public const string Pending = "Pending";
        public const string Approve = "Approved";

        // FIX 11: Corrected spelling from "Proccessing" → "Processing"
        public const string Processing = "Processing";

        public const string Cancelled = "Cancelled";
        public const string Shipped = "Shipped";
        public const string Refund = "Refund";
        public const string Rejected = "Rejected";

        // Stock reservation states for checkout lifecycle.
        public const string StockReservationNone = "None";
        public const string StockReservationReserved = "Reserved";
        public const string StockReservationCommitted = "Committed";
        public const string StockReservationReleased = "Released";

        // Session
        public const string SessionKey = "ShoppingCartSession";

        // FIX (M-13): Stripe currency as a constant — change here to support multi-region
        public const string StripeCurrency = "egp";
    }
}
