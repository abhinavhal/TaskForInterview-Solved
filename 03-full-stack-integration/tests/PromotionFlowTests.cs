using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using Npgsql;
using System.Net.Http;
using System.Text.Json;
using EcommerceTests.Helpers;
using EcommerceTests.PageObjects;
using System.IO;
using System;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace EcommerceTests.Integration
{
    [TestFixture]
    public class PromotionFlowTests : PageTest
    {
        private ApiClient _apiClient;
        private DatabaseHelper _dbHelper;
        private string _testPromotionId;
        private string _uiBase;
        private string _lastOrderId;

        [SetUp]
        public void Setup()
        {
            // load configuration
            var raw = File.ReadAllText("appsettings.json");
            using var doc = JsonDocument.Parse(raw);
            var cfg = doc.RootElement.GetProperty("TestConfiguration");
            var apiBase = cfg.GetProperty("Api").GetProperty("BaseUrl").GetString();
            _uiBase = cfg.GetProperty("UI").GetProperty("BaseUrl").GetString();
            var db = cfg.GetProperty("Database");
            var host = db.GetProperty("Host").GetString();
            var port = db.GetProperty("Port").GetInt32();
            var database = db.GetProperty("Database").GetString();
            var username = db.GetProperty("Username").GetString();
            var password = db.GetProperty("Password").GetString();

            _apiClient = new ApiClient(apiBase);
            _dbHelper = new DatabaseHelper(host, port, database, username, password);
            _testPromotionId = null;
            _lastOrderId = null;
        }

        [TearDown]
        public async Task Cleanup()
        {
            try
            {
                if (!string.IsNullOrEmpty(_testPromotionId))
                {
                    await _apiClient.DeletePromotionAsync(_testPromotionId);
                }
            }
            catch { }

            try
            {
                if (!string.IsNullOrEmpty(_lastOrderId))
                {
                    _dbHelper.Connect();
                    _dbHelper.DeleteOrder(_lastOrderId);
                    _dbHelper.Disconnect();
                }
            }
            catch { }
        }

        [Test]
        public async Task TestFullPromotionFlowHappyPath()
        {
            // create unique promotion
            var code = $"SPRING25-{Guid.NewGuid().ToString("N").Substring(0,8)}";
            var promotion = new
            {
                code = code,
                discountType = "PERCENTAGE",
                discountValue = 25,
                category = "ELECTRONICS",
                maxUses = 100,
                validFrom = DateTime.UtcNow.ToString("o"),
                validUntil = DateTime.UtcNow.AddHours(4).ToString("o")
            };

            var created = await _apiClient.CreatePromotionAsync(promotion);
            Assert.IsNotNull(created);
            _testPromotionId = created.PromotionId;

            var checkout = new CheckoutPage(Page, _uiBase);
            await checkout.NavigateAsync();
            await checkout.ApplyPromoCodeAsync(code);

            var original = await checkout.GetOriginalPriceAsync();
            var expectedDiscount = Math.Round(original * 0.25m, 2);
            await checkout.VerifyDiscountApplied(expectedDiscount);

            var orderId = await checkout.PlaceOrderAsync();
            Assert.IsNotNull(orderId);
            _lastOrderId = orderId;

            _dbHelper.Connect();
            var order = _dbHelper.GetOrderById(orderId);
            Assert.IsNotNull(order);
            var ok = _dbHelper.VerifyOrderTotals(orderId, original, expectedDiscount, original - expectedDiscount);
            Assert.IsTrue(ok, "Order totals in DB did not match expected values");
            _dbHelper.Disconnect();
        }

        [Test]
        public async Task TestInvalidPromoCode()
        {
            var checkout = new CheckoutPage(Page, _uiBase);
            await checkout.NavigateAsync();
            var bad = "INVALID-" + Guid.NewGuid().ToString("N").Substring(0,6);
            await checkout.ApplyPromoCodeAsync(bad);
            var err = await checkout.IsErrorDisplayedAsync();
            Assert.IsTrue(err, "Expected error to be displayed for invalid promo code");
            var msg = await checkout.GetErrorMessageAsync();
            Assert.IsTrue(Regex.IsMatch(msg, "invalid|not valid|does not exist", RegexOptions.IgnoreCase));
        }

        [Test]
        public async Task TestExpiredPromoCode()
        {
            var code = $"EXPIRED-{Guid.NewGuid().ToString("N").Substring(0,8)}";
            var promotion = new
            {
                code = code,
                discountType = "PERCENTAGE",
                discountValue = 25,
                category = "ELECTRONICS",
                maxUses = 10,
                validFrom = DateTime.UtcNow.AddDays(-2).ToString("o"),
                validUntil = DateTime.UtcNow.AddDays(-1).ToString("o")
            };
            var created = await _apiClient.CreatePromotionAsync(promotion);
            Assert.IsNotNull(created);
            _testPromotionId = created.PromotionId;

            var checkout = new CheckoutPage(Page, _uiBase);
            await checkout.NavigateAsync();
            await checkout.ApplyPromoCodeAsync(code);
            var err = await checkout.IsErrorDisplayedAsync();
            Assert.IsTrue(err, "Expected expired promo to show an error");
        }

        [Test]
        public async Task TestWrongCategoryPromo()
        {
            var code = $"BOOKS-{Guid.NewGuid().ToString("N").Substring(0,8)}";
            var promotion = new
            {
                code = code,
                discountType = "PERCENTAGE",
                discountValue = 50,
                category = "BOOKS",
                maxUses = 10,
                validFrom = DateTime.UtcNow.ToString("o"),
                validUntil = DateTime.UtcNow.AddHours(4).ToString("o")
            };
            var created = await _apiClient.CreatePromotionAsync(promotion);
            Assert.IsNotNull(created);
            _testPromotionId = created.PromotionId;

            var checkout = new CheckoutPage(Page, _uiBase);
            await checkout.NavigateAsync();
            await checkout.ApplyPromoCodeAsync(code);
            // For wrong category we expect no discount applied
            var discount = await checkout.GetDiscountAmountAsync();
            Assert.AreEqual(0m, discount, "Expected no discount for wrong category promo");
        }
    }
}
