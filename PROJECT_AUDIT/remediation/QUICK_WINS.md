# High-Impact Quick Wins (`QUICK_WINS.md`)

Each fix below requires **under 30–60 minutes** of engineering effort while eliminating a **Critical** or **High** severity vulnerability or workflow blocker.

---

| # | Issue ID | Est. Time | File & Line | Exact Quick-Win Action |
| :-: | :--- | :---: | :--- | :--- |
| 1 | `BE-004` | **5 min** | `TechStore/Areas/Admin/Views/Order/Details.cshtml:149` | Change `asp-action="StartProccess"` to `asp-action="StartProcess"` — immediately unblocks Admin order processing and shipping. |
| 2 | `SEC-002` | **10 min** | `TechStore/Areas/Identity/Pages/Account/RegisterConfirmation.cshtml.cs:64` | Set `DisplayConfirmAccountLink = false` and remove token link generation — closes unauthenticated OTP/email confirmation bypass. |
| 3 | `QA-001` | **15 min** | `TechStore.Tests/Services/CartServiceTests.cs:140` | Add `Product = new Product { Id = 1, IsApproved = true, StockQuantity = 10 }` to the test `ShoppingCart` — turns `dotnet test` back to 100% green (`35/35`). |
| 4 | `FE-001` | **15 min** | `TechStore.React/src/services/categoryService.ts:5` & `CategoriesController.cs:19` | Return `Ok(categories)` directly (or unwrap `r.data.data ?? r.data`) — stops `/products` and `/seller` from crashing with `TypeError` and restores Home categories. |
| 5 | `SEC-004` | **15 min** | `TechStore/Areas/Customer/Controllers/CartController.cs:69` | Add `_env.IsDevelopment() && (...)` around `CreateOrderWithoutPayment` — prevents accidental free orders in Production. |
| 6 | `SEC-001` | **30 min** | `TechStore/Areas/Identity/Pages/Account/ForgotPassword.cshtml.cs:58-77` | Email the reset callback URL via `_emailSender.SendEmailAsync` and return `RedirectToPage("./ForgotPasswordConfirmation")` uniformly — closes 1-click Admin/User Account Takeover. |
| 7 | `SEC-003` | **30 min** | `TechStore.Services/Implementation/CartService.cs:104` | Reset `vm.DiscountAmount = 0; vm.OrderHeader.DiscountAmount = 0; vm.OrderHeader.CouponCode = null;` at the top of `ApplyCoupon` (and bind a shipping DTO) — closes arbitrary Stripe discount overposting. |
| 8 | `SEC-009` | **20 min** | `TechStore/Areas/Admin/Controllers/OrderController.cs:30-31` | Project orders via `.Select(o => new { o.Id, o.Name, o.PhoneNumber, applicationUser = new { email = o.ApplicationUser.Email }, o.OrderStatus, o.TotalPrice })` — stops leaking `PasswordHash` and `OTPCode` in JSON. |
| 9 | `SEC-006` | **30 min** | `TechStore.Services/Implementation/ProductService.cs:197, 224, 250` | Read existing `Img` from DB before deleting, check `Path.GetFullPath(oldPath).StartsWith(uploadsRoot)`, and reject `codec.Info.Width > 4096 || codec.Info.Height > 4096` before `SKBitmap.Decode`. |
| 10 | `UX-002` | **15 min** | `TechStore.React/src/pages/Products/ProductsPage.tsx:103-104` | Change `<div className="flex gap-8">` to `<div className="flex flex-col sm:flex-row gap-8">` and `w-60` to `w-full sm:w-60` — fixes the `56px` crushed mobile product grid. |
| 11 | `FE-003` | **30 min** | `TechStore.React/src/context/CartContext.tsx:60` | Add a 10-line `getApiErrorMessage(err)` helper so `ProblemDetails` objects never crash `toast.error()` and plain-string errors display on `CheckoutPage`. |
| 12 | `SEC-013` | **30 min** | `TechStore.Entities.csproj:11`, `TechStore.Utilities.csproj:11`, `TechStore.React` | Replace `Microsoft.AspNetCore.Mvc.ViewFeatures 2.1.2`, upgrade `MailKit`, remove unused `EF.Sqlite`, and run `npm audit fix` — eliminates 1 Critical and 13+ High NuGet/npm CVEs. |
