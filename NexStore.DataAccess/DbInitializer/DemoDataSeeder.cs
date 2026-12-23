using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexStore.DataAccess.Data;
using NexStore.Entities.Models;
using NexStore.Utilities;

namespace NexStore.DataAccess.DbInitializer
{
    /// <summary>
    /// Seeds realistic Egyptian market prices (EGP) and design-aligned demo data for the NexStore
    /// storefront and management screens. Every step is idempotent so it is safe to run on each startup.
    /// </summary>
    internal sealed class DemoDataSeeder
    {
        private const string CustomerPassword = "Customer@123";
        private const string SellerPassword = "Seller@123";

        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _users;

        public DemoDataSeeder(ApplicationDbContext db, UserManager<ApplicationUser> users)
        {
            _db = db;
            _users = users;
        }

        public async Task SeedAsync(ApplicationUser? adminUser = null)
        {
            await SeedCategoriesAsync();
            var pricesUpdated = await SeedProductsAsync();
            await SeedProductGalleriesAsync();
            await SeedCouponsAsync();
            var customers = await SeedCustomersAsync();
            var sellerProfileId = await SeedSellersAsync();
            await SeedSellerProductsAsync(sellerProfileId);
            await SeedOrdersReviewsAndWishlistAsync(customers, adminUser);

            if (pricesUpdated)
            {
                await RecalculateOrderPricesAsync();
            }
        }

        // ── Categories (names aligned with Figma design) ─────────────────────────
        private static readonly (string[] OldNames, string Name, string Description)[] CategoryMap =
        {
            (new[] { "Headphones & Audio", "Audio" }, "صوتيات", "سماعات رأس وأذن لاسلكية وسماعات ألعاب ومكالمات بعزل ضوضاء احترافي."),
            (new[] { "Laptops", "Computers" }, "حواسيب", "لابتوبات وأجهزة حاسوب للعمل والدراسة والألعاب والإبداع."),
            (new[] { "Smartphones", "Phones" }, "هواتف", "أحدث الهواتف الذكية بكاميرات احترافية وشاشات فائقة وشحن سريع."),
            (new[] { "Smart Watches", "Wearables" }, "ساعات ذكية", "ساعات وأساور ذكية لتتبع الصحة واللياقة والمغامرات اليومية."),
            (new[] { "Tablets" }, "أجهزة لوحية", "أجهزة لوحية خفيفة وقوية للرسم والترفيه والإنتاجية أثناء التنقل."),
            (new[] { "Gaming" }, "ألعاب", "منصات ألعاب منزلية ومحمولة وإكسسوارات احترافية للاعبين."),
            (new[] { "Accessories" }, "إكسسوارات", "شواحن سريعة، موزعات منافذ، بنوك طاقة، وملحقات ذكية لمكتبك."),
        };

        private async Task SeedCategoriesAsync()
        {
            var categories = await _db.Categories.ToListAsync();
            foreach (var (oldNames, name, description) in CategoryMap)
            {
                var category = categories.FirstOrDefault(c => c.Name == name)
                    ?? categories.FirstOrDefault(c => oldNames.Contains(c.Name));

                if (category == null)
                {
                    _db.Categories.Add(new Category { Name = name, Description = description });
                }
                else
                {
                    category.Name = name;
                    category.Description = description;
                }
            }
            await _db.SaveChangesAsync();
        }

        // ── Products (Realistic Egyptian Market Prices in EGP) ───────────────────
        private sealed record ProductSeed(string Name, decimal Price, int Stock, string Category, string Image, string Description, string Keywords = "");

        private static readonly ProductSeed[] CatalogSeeds =
        {
            // Laptops (حواسيب)
            new("Apple MacBook Pro 16\" M4 Pro", 124900, 18, "حواسيب", "product_01.jpg",
                "لابتوب احترافي للمبدعين والمبرمجين. شاشة Liquid Retina XDR مقاس 16 بوصة ومعالج M4 Pro الخارق مع بطارية تدوم حتى 22 ساعة.", "MacBook Laptop لابتوب أبل ماك بوك"),
            new("Dell XPS 15 OLED", 89500, 22, "حواسيب", "product_02.jpg",
                "لابتوب نحيف بتصميم ألومنيوم فاخر. شاشة OLED بدقة 3.5K حواف فائقة النحافة وأداء مثالي للأعمال والتصميم.", "Dell XPS Laptop ديل لابتوب"),
            new("ASUS ROG Zephyrus G16", 84900, 9, "حواسيب", "product_03.jpg",
                "لابتوب ألعاب وصناعة محتوى خفيف الوزن. بطاقة RTX 4070 وشاشة OLED بمعدل تحديث 240Hz وتبريد هادئ.", "ASUS Gaming Laptop أسوس لابتوب العاب"),
            new("Lenovo ThinkPad X1 Carbon Gen 12", 76500, 15, "حواسيب", "product_04.jpg",
                "لابتوب الأعمال الأخف والأكثر متانة بهيكل ألياف الكربون ولوحة مفاتيح احترافية مريحة لساعات العمل الطويلة.", "Lenovo ThinkPad Laptop لينوفو لابتوب"),
            new("HP Spectre x360 14", 67900, 14, "حواسيب", "product_05.jpg",
                "لابتوب قابل للطي 360 درجة. شاشة لمس OLED تدعم القلم الرقمي، مثالي للعروض التقديمية وتدوين الملاحظات.", "HP Spectre 2-in-1 اتش بي لابتوب"),

            // Smartphones (هواتف)
            new("Apple iPhone 16 Pro Max", 68900, 24, "هواتف", "product_06.jpg",
                "هاتف رائد بهيكل تيتانيوم وشريحة A18 Pro. نظام كاميرات احترافي بدقة 48MP مع تقريب بصري 5x وتصوير 4K ProRes.", "iPhone Apple Phone ايفون موبايل هاتف"),
            new("Samsung Galaxy S25 Ultra", 64500, 19, "هواتف", "product_07.jpg",
                "قمة هواتف أندرويد مع قلم S Pen مدمج. شاشة Dynamic AMOLED 2X ساطعة وكاميرا 200MP مدعومة بالذكاء الاصطناعي.", "Samsung Galaxy Ultra سامسونج موبايل هاتف"),
            new("Google Pixel 9 Pro", 47900, 16, "هواتف", "product_08.jpg",
                "تجربة أندرويد الأنقى مع كاميرا احترافية ومعالجة صور ذكية وتحديثات نظام مضمونة لمدة 7 سنوات.", "Google Pixel Phone جوجل بيكسل موبايل"),
            new("OnePlus 13 5G", 38500, 20, "هواتف", "product_09.jpg",
                "هاتف فائق السرعة بشحن 100 واط يشحن البطارية بالكامل في أقل من نصف ساعة مع شاشة 120Hz سلسة.", "OnePlus Phone ون بلس هاتف"),
            new("Xiaomi 15 Ultra", 44900, 12, "هواتف", "product_10.jpg",
                "كاميرات مطوّرة بالتعاون مع Leica لالتقاط صور فوتوغرافية سينمائية وتفاصيل مذهلة في الإضاءة الليلية.", "Xiaomi Phone شاومي موبايل"),

            // Audio & Headphones (صوتيات)
            new("Sony WH-1000XM6", 17499, 26, "صوتيات", "product_11.jpg",
                "الجيل الأحدث من سماعات العزل الصوتي الأسطورية من سوني مع 8 ميكروفونات ودعم LDAC عالي الدقة.", "Sony Headphones سماعة سوني عزل"),
            new("Apple AirPods Pro 3", 11999, 35, "صوتيات", "product_12.jpg",
                "سماعات أذن لاسلكية بعزل ضوضاء ذكي وصوت مكاني تكيّفي مع علبة شحن لاسلكية مقاومة للماء والغبار.", "AirPods Earbuds سماعة ايربودز"),
            new("Bose QuietComfort Ultra", 18900, 11, "صوتيات", "product_13.jpg",
                "أقصى درجات الراحة على الأذن مع تقنية الصوت الغامر Immersive Audio للسفر الطويل والتركيز العميق.", "Bose Headphones سماعة بوز"),
            new("Samsung Galaxy Buds3 Pro", 8999, 28, "صوتيات", "product_14.jpg",
                "سماعات أذن لاسلكية بتصميم عصري ومكبر صوت مزدوج لتفاصيل صوتية نقية بدقة 24-bit Hi-Fi.", "Galaxy Buds سماعة سامسونج"),
            new("Jabra Evolve2 85", 15900, 0, "صوتيات", "product_15.jpg",
                "سماعة الاجتماعات والعمل عن بُعد الاحترافية مع ذراع ميكروفون مخفي وعزل ضوضاء المكتب بالكامل.", "Jabra Headset سماعة عمل"),

            // Tablets (أجهزة لوحية)
            new("Apple iPad Pro 13\" M4", 58500, 15, "أجهزة لوحية", "product_16.jpg",
                "أنحف جهاز من أبل على الإطلاق بشاشة Tandem OLED المذهلة ومعالج M4 للرسم الهندسي والمونتاج.", "iPad Pro Tablet ايباد تابلت"),
            new("Samsung Galaxy Tab S10 Ultra", 54900, 10, "أجهزة لوحية", "product_17.jpg",
                "جهاز لوحي بشاشة عملاقة 14.6 بوصة مقاومة للانعكاس مع قلم S Pen ومقاومة الماء بمعيار IP68.", "Galaxy Tab Tablet تابلت سامسونج"),
            new("Microsoft Surface Pro 11", 49900, 8, "أجهزة لوحية", "product_18.jpg",
                "مرونة التابلت وقوة اللابتوب بنظام Windows الكامل ومعالج Copilot+ الذكي وبطارية تدوم 14 ساعة.", "Surface Pro Tablet سيرفس تابلت"),
            new("Lenovo Tab P12 Pro", 24500, 19, "أجهزة لوحية", "product_19.jpg",
                "تابلت متكامل للدراسة ومشاهدة المحتوى بشاشة AMOLED وأربع سماعات JBL بتقنية Dolby Atmos.", "Lenovo Tablet تابلت لينوفو"),
            new("Apple iPad Air M3", 33900, 24, "أجهزة لوحية", "product_20.jpg",
                "توازن مثالي بين الخفة والأداء القوي بمعالج M3 ودعم Apple Pencil Pro للطلاب والمصممين.", "iPad Air Tablet ايباد اير"),

            // Smart Watches (ساعات ذكية)
            new("Apple Watch Ultra 3", 39900, 13, "ساعات ذكية", "product_21.jpg",
                "ساعة المغامرات والرياضات الاحترافية بهيكل تيتانيوم طبيعي وشاشة ياقوتية ساطعة وبطارية 72 ساعة.", "Apple Watch Smartwatch ساعة ابل"),
            new("Samsung Galaxy Watch 7 Ultra", 26900, 17, "ساعات ذكية", "product_22.jpg",
                "ساعة ذكية متينة بتصميم الوسادة الرياضية ومستشعر BioActive المتطور لقياس المؤشرات الحيوية بدقة.", "Galaxy Watch Smartwatch ساعة سامسونج"),
            new("Garmin Fenix 8 Sapphire Solar", 41500, 4, "ساعات ذكية", "product_23.jpg",
                "ساعة رياضية احترافية تُشحن بالطاقة الشمسية مع خرائط طبوغرافية مدمجة وكشاف LED مدمج.", "Garmin Watch ساعة جارمن"),
            new("Google Pixel Watch 3 45mm", 16500, 21, "ساعات ذكية", "product_24.jpg",
                "ساعة ذكية أنيقة بحواف نحيفة وتتبع متكامل للجري والتمارين اليومية بالتعاون مع Fitbit.", "Pixel Watch ساعة ذكية"),
            new("Huawei Watch GT 5 Pro", 13900, 26, "ساعات ذكية", "product_25.jpg",
                "تصميم كلاسيكي فاخر من التيتانيوم والسيراميك مع بطارية استثنائية تدوم حتى 14 يوماً بشحنة واحدة.", "Huawei Watch ساعة هواوي"),

            // Gaming (ألعاب)
            new("Sony PlayStation 5 Pro", 36900, 7, "ألعاب", "product_26.jpg",
                "منصة الألعاب الأقوى بتقنية PSSR للترقية الذكية إلى 4K بمعدل 120 إطاراً ومساحة تخزين 2TB SSD.", "PS5 PlayStation بلايستيشن العاب"),
            new("Microsoft Xbox Series X", 26500, 12, "ألعاب", "product_27.jpg",
                "تشغيل فائق السرعة بدقة 4K حقيقية مع ميزة Quick Resume للتنقل الفوري بين عدة ألعاب.", "Xbox Console اكس بوكس العاب"),
            new("Nintendo Switch 2", 21900, 3, "ألعاب", "product_28.jpg",
                "الجيل الجديد من المنصة الهجينة بشاشة أكبر 8 بوصات ووحدات تحكم مغناطيسية للعب المنزلي والمحمول.", "Nintendo Switch نينتندو سويتش"),
            new("Razer DeathAdder V3 Pro", 6299, 45, "ألعاب", "product_29.jpg",
                "ماوس ألعاب لاسلكي احترافي بوزن 63 جراماً فقط وحساس بصري Focus Pro بدقة 30,000 DPI.", "Razer Mouse ماوس قيمنق العاب"),
            new("SteelSeries Arctis Nova Pro Wireless", 15499, 15, "ألعاب", "product_30.jpg",
                "سماعة ألعاب احترافية بنظام بطاريتين قابلتين للتبديل السريع وعزل ضوضاء نشط وصوت محيطي 360 درجة.", "SteelSeries Gaming Headset سماعة قيمنق"),

            // Smart Accessories (إكسسوارات)
            new("Anker Prime 140W GaN Charger", 3899, 50, "إكسسوارات", "0475e0ae-f4ab-4b66-8b5c-bd3a2309d219.webp",
                "شاحن مكتبي فائق السرعة بتقنية GaN بقدرة 140 واط مع شاشة رقمية ذكية لشحن اللابتوب والهاتف معاً.", "Charger GaN شاحن سريع انكر"),
            new("Keychron Q1 Pro Wireless Mechanical", 8900, 18, "إكسسوارات", "10e80d9f-53ec-4d78-8543-8ca313534cf1.webp",
                "لوحة مفاتيح ميكانيكية لاسلكية بهيكل ألومنيوم كامل ومفاتيح قابلة للتبديل السريع لتجربة كتابة فاخرة.", "Keyboard Mechanical كيبورد ميكانيكي"),
            new("Logitech MX Master 3S Wireless", 4799, 34, "إكسسوارات", "18739726-7a4f-4647-90e1-38727ea86ced.webp",
                "الماوس الأول للمبرمجين والمصممين بعجلة تمرير كهرومغناطيسية MagSpeed ونقرات هادئة تماماً.", "Logitech Mouse ماوس لوجيتك"),
            new("MagSafe 3-in-1 Wireless Stand", 4950, 29, "إكسسوارات", "1d505e87-85a5-48c3-b1cb-df9ee8e69405.webp",
                "قاعدة شحن لاسلكية مغناطيسية أنيقة تشحن الهاتف والساعة الذكية والسماعة اللاسلكية في آن واحد.", "MagSafe Stand شاحن لاسلكي"),
            new("SanDisk Extreme Portable SSD 2TB", 7850, 31, "إكسسوارات", "1ff39041-28f7-4486-97b3-23c0b9ded734.webp",
                "قرص تخزين خارجي فائق السرعة حتى 1050MB/s مقاوم للصدمات والمياه لنقل مشاريع الفيديو والصور.", "SSD Storage هارد خارجي"),
            new("CalDigit Thunderbolt 4 Pro Dock", 13500, 14, "إكسسوارات", "22c2301d-b178-4b2e-8e9f-e58cc42d12fe.webp",
                "محطة توصيل احترافية بـ 18 منفذاً لتحويل اللابتوب إلى محطة عمل متكاملة بشاشتين 4K بكابل واحد.", "Dock USB-C Hub موزع منافذ"),

            // The 4 Featured Storefront Picks inserted LAST so OrderByDescending(Id) displays them first!
            new("Pro Camera Phone", 46500, 30, "هواتف", "product_06.jpg",
                "هاتف ذكي بكاميرا احترافية ثلاثية العدسات. مستشعر رئيسي كبير يلتقط أدق التفاصيل في الإضاءة الليلية مع تثبيت بصري وتصوير فيديو سينمائي 4K وشاشة OLED بتردد 120Hz.", "Pro Camera Phone هاتف موبايل كاميرا"),
            new("Galaxy S21 5G", 24999, 27, "هواتف", "product_07.jpg",
                "هاتف ذكي سريع بشاشة Dynamic AMOLED مشرقة بمعدل تحديث 120Hz، دعم كامل لشبكات الجيل الخامس 5G، وتصميم انسيابي خفيف يناسب الاستخدام اليومي المكثف.", "Galaxy S21 5G Phone هاتف سامسونج جالاكسي"),
            new("StudioBook 14 OLED", 48900, 25, "حواسيب", "product_04.jpg",
                "لابتوب نحيف وخفيف مصمم للإبداع والعمل اليومي. شاشة OLED مقاس 14 بوصة بدقة 2.8K وتغطية ألوان 100% DCI-P3 مع هيكل معدني أنيق وبطارية تدوم طوال اليوم.", "StudioBook 14 OLED Laptop لابتوب حاسوب"),
            new("QuietTone Wireless", 6499, 40, "صوتيات", "product_11.jpg",
                "سماعات رأس لاسلكية. سماعة لاسلكية بتصميم يُحيط بالأذن، للاستماع أثناء العمل أو التنقّل، مع عزل ضوضاء نشط وبطارية تدوم حتى 40 ساعة.", "QuietTone Wireless Headphones سماعات رأس لاسلكية صوتيات"),
        };

        private async Task<bool> SeedProductsAsync()
        {
            var quietTone = await _db.Products.FirstOrDefaultAsync(p => p.Name == "QuietTone Wireless");
            if (quietTone != null && quietTone.Price >= 5000m)
            {
                return false;
            }

            var categories = await _db.Categories.ToDictionaryAsync(c => c.Name, c => c.Id);
            var existing = await _db.Products.Where(p => p.SellerProfileId == null).OrderBy(p => p.Id).ToListAsync();

            for (var i = 0; i < CatalogSeeds.Length; i++)
            {
                var seed = CatalogSeeds[i];
                var product = existing.FirstOrDefault(p => p.Name == seed.Name);

                if (product == null && i < 30 && i < existing.Count)
                {
                    product = existing[i];
                }

                if (product == null)
                {
                    product = new Product();
                    _db.Products.Add(product);
                }

                product.Name = seed.Name;
                product.Price = seed.Price;
                product.StockQuantity = seed.Stock;
                product.Description = seed.Description;
                product.CategoryId = categories[seed.Category];
                product.Img = "/Images/Products/" + seed.Image;
                product.IsApproved = true;
                product.SearchText = $"{seed.Name} {seed.Description} {seed.Category} {seed.Keywords}".Trim();
            }

            await _db.SaveChangesAsync();
            return true;
        }

        // ── Product galleries (every product gets extra photos for the details-page gallery) ──
        private async Task SeedProductGalleriesAsync()
        {
            var products = await _db.Products
                .Include(p => p.Images)
                .Where(p => p.SellerProfileId == null && !string.IsNullOrEmpty(p.Img))
                .OrderBy(p => p.Id)
                .ToListAsync();

            var changed = false;
            foreach (var group in products.GroupBy(p => p.CategoryId))
            {
                // Photos of sibling products in the same category act as additional views of this product.
                var pool = group.Select(p => p.Img).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

                foreach (var product in group)
                {
                    if (product.Images.Count > 0) continue;

                    var others = pool.Where(url => !string.Equals(url, product.Img, StringComparison.OrdinalIgnoreCase)).ToList();
                    if (others.Count == 0) continue;

                    var start = Math.Abs(product.Id) % others.Count;
                    var extras = Enumerable.Range(0, Math.Min(3, others.Count))
                        .Select(i => others[(start + i) % others.Count])
                        .ToList();

                    for (var i = 0; i < extras.Count; i++)
                    {
                        product.Images.Add(new ProductImage { ImageUrl = extras[i], DisplayOrder = i + 1 });
                    }
                    changed = true;
                }
            }

            if (changed) await _db.SaveChangesAsync();
        }

        // ── Coupons (Realistic EGP thresholds) ───────────────────────────────────
        private async Task SeedCouponsAsync()
        {
            var now = DateTimeOffset.UtcNow;
            var specs = new[]
            {
                (OldCode: "NEX10", Code: "NEX10", Type: CouponDiscountTypes.Percentage, Val: 10m, Min: 0m, Active: true, StartDays: -30, EndDays: (int?)null),
                (OldCode: "WELCOME50", Code: "WELCOME500", Type: CouponDiscountTypes.Fixed, Val: 500m, Min: 5000m, Active: true, StartDays: -30, EndDays: (int?)null),
                (OldCode: "TECH15", Code: "TECH15", Type: CouponDiscountTypes.Percentage, Val: 15m, Min: 25000m, Active: true, StartDays: -7, EndDays: (int?)30),
                (OldCode: "AUDIO20", Code: "AUDIO20", Type: CouponDiscountTypes.Percentage, Val: 20m, Min: 5000m, Active: true, StartDays: -3, EndDays: (int?)10),
                (OldCode: "SUMMER25", Code: "SUMMER25", Type: CouponDiscountTypes.Percentage, Val: 25m, Min: 10000m, Active: false, StartDays: -120, EndDays: (int?)-60),
            };

            var existing = await _db.Coupons.ToListAsync();
            foreach (var spec in specs)
            {
                var coupon = existing.FirstOrDefault(c => c.Code == spec.Code || c.Code == spec.OldCode);
                if (coupon == null)
                {
                    coupon = new Coupon();
                    _db.Coupons.Add(coupon);
                }

                coupon.Code = spec.Code;
                coupon.DiscountType = spec.Type;
                coupon.DiscountValue = spec.Val;
                coupon.MinimumOrderAmount = spec.Min;
                coupon.IsActive = spec.Active;
                coupon.StartsAt = now.AddDays(spec.StartDays);
                coupon.EndsAt = spec.EndDays.HasValue ? now.AddDays(spec.EndDays.Value) : null;
            }

            await _db.SaveChangesAsync();
        }

        // ── Customers ────────────────────────────────────────────────────────────
        private static readonly (string Email, string Name, string City, string Address, string Phone)[] CustomerSeeds =
        {
            ("nour@nexstore.test", "نور علي", "القاهرة", "١٢ شارع التحرير، الدقي", "01012345678"),
            ("omar@nexstore.test", "عمر حسن", "الجيزة", "٤ شارع الهرم، الطالبية", "01123456789"),
            ("mariam@nexstore.test", "مريم عادل", "طنطا", "٢٨ شارع البحر، وسط البلد", "01234567890"),
            ("karim@nexstore.test", "كريم سمير", "الإسكندرية", "٧ طريق الكورنيش، سيدي جابر", "01098765432"),
            ("sara@nexstore.test", "سارة محمود", "المنصورة", "١٥ شارع الجمهورية", "01555123456"),
            ("youssef@nexstore.test", "يوسف خالد", "أسيوط", "٣ شارع الجامعة", "01066554433"),
            ("laila@nexstore.test", "ليلى إبراهيم", "القاهرة", "٢٢ شارع عباس العقاد، مدينة نصر", "01277889900"),
            ("ahmed@nexstore.test", "أحمد فؤاد", "بورسعيد", "٩ شارع فلسطين", "01199887766"),
        };

        private async Task<List<ApplicationUser>> SeedCustomersAsync()
        {
            var result = new List<ApplicationUser>();
            foreach (var (email, name, city, address, phone) in CustomerSeeds)
            {
                var user = await _users.FindByEmailAsync(email);
                if (user == null)
                {
                    user = new ApplicationUser
                    {
                        UserName = email,
                        Email = email,
                        Name = name,
                        City = city,
                        Address = address,
                        PhoneNumber = phone,
                        EmailConfirmed = true
                    };
                    var created = await _users.CreateAsync(user, CustomerPassword);
                    if (!created.Succeeded) continue;
                    await _users.AddToRoleAsync(user, SD.CustomerRole);
                }
                result.Add(user);
            }
            return result;
        }

        // ── Sellers ──────────────────────────────────────────────────────────────
        private async Task<int?> SeedSellersAsync()
        {
            var sellers = new[]
            {
                (Email: "smarttech@nexstore.test", Name: "حسام الدين", City: "القاهرة", Business: "متجر التقنية الذكية", About: "موزع معتمد للإكسسوارات والأجهزة الذكية منذ ٢٠١٨.", Status: SD.SellerApproved),
                (Email: "soundhouse@nexstore.test", Name: "منى رشاد", City: "الإسكندرية", Business: "بيت الصوتيات", About: "متخصصون في السماعات وأنظمة الصوت المنزلية.", Status: SD.SellerPending),
                (Email: "gamezone@nexstore.test", Name: "طارق نبيل", City: "الجيزة", Business: "جيم زون", About: "كل ما يحتاجه اللاعب من منصات وإكسسوارات.", Status: SD.SellerPending),
            };

            int? approvedProfileId = null;
            foreach (var seller in sellers)
            {
                var user = await _users.FindByEmailAsync(seller.Email);
                if (user == null)
                {
                    user = new ApplicationUser
                    {
                        UserName = seller.Email,
                        Email = seller.Email,
                        Name = seller.Name,
                        City = seller.City,
                        Address = seller.City,
                        EmailConfirmed = true
                    };
                    var created = await _users.CreateAsync(user, SellerPassword);
                    if (!created.Succeeded) continue;
                    await _users.AddToRoleAsync(user, SD.CustomerRole);
                    if (seller.Status == SD.SellerApproved)
                        await _users.AddToRoleAsync(user, SD.SellerRole);
                }

                var profile = await _db.SellerProfiles.FirstOrDefaultAsync(p => p.ApplicationUserId == user.Id);
                if (profile == null)
                {
                    profile = new SellerProfile
                    {
                        ApplicationUserId = user.Id,
                        BusinessName = seller.Business,
                        Description = seller.About,
                        Status = seller.Status,
                        CreatedAt = DateTimeOffset.UtcNow.AddDays(seller.Status == SD.SellerApproved ? -40 : -1),
                        ReviewedAt = seller.Status == SD.SellerApproved ? DateTimeOffset.UtcNow.AddDays(-38) : null
                    };
                    _db.SellerProfiles.Add(profile);
                    await _db.SaveChangesAsync();
                }

                if (seller.Status == SD.SellerApproved) approvedProfileId = profile.Id;
            }
            return approvedProfileId;
        }

        private async Task SeedSellerProductsAsync(int? sellerProfileId)
        {
            if (sellerProfileId == null) return;

            var categories = await _db.Categories.ToDictionaryAsync(c => c.Name, c => c.Id);
            var pending = new[]
            {
                ("Nex Buds Lite", 1899m, 60, "صوتيات", "product_14.jpg", "سماعات أذن اقتصادية. صوت واضح وبطارية تدوم 24 ساعة مع علبة الشحن."),
                ("SmartBand Fit 2", 1450m, 80, "ساعات ذكية", "product_24.jpg", "سوار لياقة ذكي. تتبع الخطوات والنوم ونبض القلب بشاشة ملونة."),
                ("ProDock USB-C Hub", 2499m, 50, "إكسسوارات", "22c2301d-b178-4b2e-8e9f-e58cc42d12fe.webp", "موزع منافذ 8 في 1. منافذ HDMI و USB-A وقارئ بطاقات وشحن 100 واط."),
            };

            var existingSellerProducts = await _db.Products.Where(p => p.SellerProfileId == sellerProfileId).ToListAsync();
            foreach (var (name, price, stock, category, image, description) in pending)
            {
                var item = existingSellerProducts.FirstOrDefault(p => p.Name == name);
                if (item == null)
                {
                    item = new Product
                    {
                        Name = name,
                        SellerProfileId = sellerProfileId,
                        IsApproved = false
                    };
                    _db.Products.Add(item);
                }

                item.Price = price;
                item.StockQuantity = stock;
                item.CategoryId = categories[category];
                item.Img = "/Images/Products/" + image;
                item.Description = description;
                item.SearchText = $"{name} {description} {category}";
            }
            await _db.SaveChangesAsync();
        }

        // ── Orders, verified reviews and wishlists ──────────────────────────────
        private sealed record OrderSeed(int Customer, int DaysAgo, (string Product, int Count)[] Items, string Status, string Payment);

        private async Task SeedOrdersReviewsAndWishlistAsync(List<ApplicationUser> customers, ApplicationUser? adminUser)
        {
            if (customers.Count < CustomerSeeds.Length) return;
            var customerIds = customers.Select(c => c.Id).ToList();
            if (await _db.OrderHeaders.AnyAsync(o => customerIds.Contains(o.ApplicationUserId))) return;

            var products = await _db.Products.Where(p => p.IsApproved).ToDictionaryAsync(p => p.Name, p => p);
            Product P(string name) => products[name];

            var seeds = new[]
            {
                new OrderSeed(0, 0, new[] { ("QuietTone Wireless", 1) }, SD.Approve, SD.Approve),
                new OrderSeed(1, 1, new[] { ("StudioBook 14 OLED", 1) }, SD.Processing, SD.Approve),
                new OrderSeed(2, 1, new[] { ("Galaxy S21 5G", 1) }, SD.Pending, SD.Pending),
                new OrderSeed(3, 2, new[] { ("Pro Camera Phone", 1) }, SD.Shipped, SD.Approve),
                new OrderSeed(4, 2, new[] { ("Apple AirPods Pro 3", 2) }, SD.Shipped, SD.Approve),
                new OrderSeed(5, 3, new[] { ("Sony PlayStation 5 Pro", 1), ("Razer DeathAdder V3 Pro", 1) }, SD.Shipped, SD.Approve),
                new OrderSeed(6, 3, new[] { ("StudioBook 14 OLED", 1) }, SD.Shipped, SD.Approve),
                new OrderSeed(7, 4, new[] { ("Apple Watch Ultra 3", 1), ("Galaxy S21 5G", 1) }, SD.Shipped, SD.Approve),
                new OrderSeed(0, 4, new[] { ("Samsung Galaxy Buds3 Pro", 1) }, SD.Shipped, SD.Approve),
                new OrderSeed(1, 5, new[] { ("Bose QuietComfort Ultra", 1) }, SD.Cancelled, SD.Refund),
                new OrderSeed(2, 5, new[] { ("Apple MacBook Pro 16\" M4 Pro", 1) }, SD.Shipped, SD.Approve),
                new OrderSeed(3, 6, new[] { ("Nintendo Switch 2", 1), ("SteelSeries Arctis Nova Pro Wireless", 1) }, SD.Shipped, SD.Approve),
                new OrderSeed(4, 6, new[] { ("QuietTone Wireless", 1), ("Google Pixel Watch 3 45mm", 1) }, SD.Shipped, SD.Approve),
                new OrderSeed(6, 0, new[] { ("QuietTone Wireless", 2) }, SD.Approve, SD.Approve),
            };

            var carriers = new[] { "Aramex", "Bosta", "DHL Express" };
            var now = DateTimeOffset.UtcNow;
            var orders = new List<(OrderSeed Seed, OrderHeader Header)>();

            for (var i = 0; i < seeds.Length; i++)
            {
                var seed = seeds[i];
                var customer = customers[seed.Customer];
                var info = CustomerSeeds[seed.Customer];
                var orderDate = now.AddDays(-seed.DaysAgo).AddHours(-(i % 5) - 1);
                var paid = seed.Payment == SD.Approve || seed.Payment == SD.Refund;

                var header = new OrderHeader
                {
                    ApplicationUserId = customer.Id,
                    OrderDate = orderDate,
                    ShippingDate = seed.Status == SD.Shipped ? orderDate.AddDays(1) : orderDate,
                    PaymentDate = paid ? orderDate : default,
                    TotalPrice = seed.Items.Sum(item => P(item.Product).Price * item.Count),
                    OrderStatus = seed.Status,
                    PaymentStatus = seed.Payment,
                    TrackingNumber = seed.Status == SD.Shipped ? $"NX{orderDate:yyMMdd}{1000 + i}" : null,
                    Carrier = seed.Status == SD.Shipped ? carriers[i % carriers.Length] : null,
                    StockReservationStatus = seed.Status == SD.Cancelled ? SD.StockReservationReleased
                        : paid ? SD.StockReservationCommitted : SD.StockReservationNone,
                    PaymentConfirmationEmailSentAt = paid ? orderDate : null,
                    LastStatusNotificationSentFor = seed.Status,
                    Name = info.Name,
                    City = info.City,
                    Address = info.Address,
                    PhoneNumber = info.Phone
                };
                _db.OrderHeaders.Add(header);
                orders.Add((seed, header));
            }

            if (adminUser != null)
            {
                var adminOrder1 = new OrderHeader
                {
                    ApplicationUserId = adminUser.Id,
                    OrderDate = now.AddDays(-2),
                    ShippingDate = now.AddDays(-1),
                    PaymentDate = now.AddDays(-2),
                    TotalPrice = P("QuietTone Wireless").Price + P("Anker Prime 140W GaN Charger").Price,
                    OrderStatus = SD.Shipped,
                    PaymentStatus = SD.Approve,
                    TrackingNumber = $"NX{now.AddDays(-1):yyMMdd}9901",
                    Carrier = "Bosta",
                    StockReservationStatus = SD.StockReservationCommitted,
                    PaymentConfirmationEmailSentAt = now.AddDays(-2),
                    LastStatusNotificationSentFor = SD.Shipped,
                    Name = adminUser.Name,
                    City = "القاهرة",
                    Address = "شارع التسعين، التجمع الخامس",
                    PhoneNumber = "01000000000"
                };
                _db.OrderHeaders.Add(adminOrder1);
                await _db.SaveChangesAsync();

                _db.OrderDetails.AddRange(
                    new OrderDetail { OrderHeaderId = adminOrder1.Id, ProductId = P("QuietTone Wireless").Id, Price = P("QuietTone Wireless").Price, Count = 1 },
                    new OrderDetail { OrderHeaderId = adminOrder1.Id, ProductId = P("Anker Prime 140W GaN Charger").Id, Price = P("Anker Prime 140W GaN Charger").Price, Count = 1 }
                );

                foreach (var wlName in new[] { "QuietTone Wireless", "StudioBook 14 OLED", "Pro Camera Phone", "Apple Watch Ultra 3" })
                {
                    var pid = P(wlName).Id;
                    if (!await _db.WishlistItems.AnyAsync(w => w.ApplicationUserId == adminUser.Id && w.ProductId == pid))
                    {
                        _db.WishlistItems.Add(new WishlistItem { ApplicationUserId = adminUser.Id, ProductId = pid });
                    }
                }
            }
            else
            {
                await _db.SaveChangesAsync();
            }

            foreach (var (seed, header) in orders)
            {
                foreach (var (productName, count) in seed.Items)
                {
                    _db.OrderDetails.Add(new OrderDetail
                    {
                        OrderHeaderId = header.Id,
                        ProductId = P(productName).Id,
                        Price = P(productName).Price,
                        Count = count
                    });
                }
            }
            await _db.SaveChangesAsync();

            var reviews = new[]
            {
                (Order: 13, Product: "QuietTone Wireless", Rating: 5, Title: "خفيفة ومريحة طوال اليوم", Comment: "أستخدمها يومياً في العمل والمكالمات، عزل الضوضاء ممتاز والبطارية تدوم أياماً طويلة دون شحن.", Status: SD.ReviewApproved),
                (Order: 12, Product: "QuietTone Wireless", Rating: 5, Title: "نقاء صوت استثنائي", Comment: "تفاصيل الصوت واضحة جداً والباس متوازن، تستحق كل جنيه والتوصيل كان سريعاً.", Status: SD.ReviewApproved),
                (Order: 6, Product: "StudioBook 14 OLED", Rating: 5, Title: "شاشة OLED خرافية", Comment: "ألوان الشاشة مذهلة والوزن خفيف جداً للتنقل اليومي، والبطارية تكمل يوم الشغل مرتاح.", Status: SD.ReviewApproved),
                (Order: 7, Product: "Galaxy S21 5G", Rating: 5, Title: "سلاسة وسرعة ممتازة", Comment: "الشاشة 120Hz سريعة جداً في التصفح والكاميرا ممتازة في الإضاءة النهارية والليلية.", Status: SD.ReviewApproved),
                (Order: 3, Product: "Pro Camera Phone", Rating: 5, Title: "كاميرا احترافية بمعنى الكلمة", Comment: "الصور الليلية واضحة جداً وتصوير الفيديو ثابت وسينمائي. أفضل هاتف استخدمته حتى الآن.", Status: SD.ReviewApproved),
                (Order: 4, Product: "Apple AirPods Pro 3", Rating: 5, Title: "عزل ممتاز", Comment: "العزل رائع في المواصلات والصوت نقي. التوصيل كان في نفس اليوم تقريباً.", Status: SD.ReviewApproved),
                (Order: 5, Product: "Sony PlayStation 5 Pro", Rating: 5, Title: "قوة حقيقية", Comment: "الألعاب تعمل بسلاسة بدقة 4K. التغليف كان ممتازاً والجهاز أصلي بالضمان.", Status: SD.ReviewApproved),
                (Order: 7, Product: "Apple Watch Ultra 3", Rating: 5, Title: "ساعة متينة وعملية", Comment: "البطارية ممتازة وتتبع التمارين دقيق جداً والشاشة واضحة تحت الشمس.", Status: SD.ReviewApproved),
                (Order: 8, Product: "Samsung Galaxy Buds3 Pro", Rating: 4, Title: "صوت جميل ومريحة", Comment: "مريحة في الأذن والصوت متوازن، العزل جيد جداً بالنسبة لحجمها.", Status: SD.ReviewApproved),
                (Order: 10, Product: "Apple MacBook Pro 16\" M4 Pro", Rating: 5, Title: "وحش في المونتاج والبرمجة", Comment: "أعمل عليه في المونتاج يومياً بدون أي تأخير، والشاشة الأفضل في فئتها.", Status: SD.ReviewApproved),
                (Order: 11, Product: "Nintendo Switch 2", Rating: 5, Title: "متعة للعائلة كلها", Comment: "الشاشة الجديدة أكبر وأوضح بمراحل، والشحن وصل سريعاً ومغلفاً بعناية.", Status: SD.ReviewApproved),
                (Order: 0, Product: "QuietTone Wireless", Rating: 4, Title: "قيمة ممتازة مقابل السعر", Comment: "صوت قوي وعزل محترم بسعر مناسب، أتمنى فقط لو كانت الحقيبة أصغر قليلاً.", Status: SD.ReviewPending),
            };

            foreach (var review in reviews)
            {
                var header = orders[review.Order].Header;
                _db.ProductReviews.Add(new ProductReview
                {
                    ProductId = P(review.Product).Id,
                    ApplicationUserId = header.ApplicationUserId,
                    VerifiedOrderId = header.Id,
                    Rating = review.Rating,
                    Title = review.Title,
                    Comment = review.Comment,
                    Status = review.Status,
                    CreatedAt = header.OrderDate.AddHours(6),
                    ReviewedAt = review.Status == SD.ReviewApproved ? header.OrderDate.AddHours(9) : null
                });
            }

            var wishlist = new[]
            {
                (0, "StudioBook 14 OLED"), (0, "Apple Watch Ultra 3"), (1, "Sony PlayStation 5 Pro"),
                (2, "QuietTone Wireless"), (3, "Apple iPad Pro 13\" M4"), (6, "Pro Camera Phone"),
            };
            foreach (var (customer, product) in wishlist)
            {
                _db.WishlistItems.Add(new WishlistItem { ApplicationUserId = customers[customer].Id, ProductId = P(product).Id });
            }

            await _db.SaveChangesAsync();
        }

        // Keeps existing seeded order totals aligned when product prices are upgraded to realistic EGP
        private async Task RecalculateOrderPricesAsync()
        {
            var details = await _db.OrderDetails.Include(d => d.Product).ToListAsync();
            foreach (var detail in details)
            {
                if (detail.Product != null)
                {
                    detail.Price = detail.Product.Price;
                }
            }
            await _db.SaveChangesAsync();

            var headers = await _db.OrderHeaders.ToListAsync();
            var totalsByOrder = details
                .GroupBy(d => d.OrderHeaderId)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Price * x.Count));

            foreach (var header in headers)
            {
                if (totalsByOrder.TryGetValue(header.Id, out var subtotal))
                {
                    header.TotalPrice = Math.Max(0m, subtotal - header.DiscountAmount);
                }
            }
            await _db.SaveChangesAsync();
        }
    }
}
