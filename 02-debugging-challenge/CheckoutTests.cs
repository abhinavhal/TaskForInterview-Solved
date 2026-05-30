using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace EcommerceTests.Integration
{
    [TestFixture]
    public class CheckoutTests : PageTest
    {
        [Test]
        public async Task TestCheckoutProcessWithDiscount()
        {
            // Navigate to product page
            var baseUrl = Environment.GetEnvironmentVariable("STAGING_BASE_URL") ?? "https://staging.example-shop.com";
            await Page.GotoAsync(baseUrl + "/products/laptop-pro", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });

            // Add to cart and wait for cart count to update
            var addToCartBtn = Page.Locator("#add-to-cart");
            await addToCartBtn.ClickAsync();
            await Page.Locator(".cart-count").WaitForAsync(new LocatorWaitForOptions { Timeout = 10000 });

            await Page.GotoAsync(baseUrl + "/cart", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });

            var priceElement = Page.Locator(".cart-total");
            var priceText = (await priceElement.InnerTextAsync()) ?? "0";
            var originalPrice = Decimal.Parse(priceText.Replace("$", "").Replace(",", "").Trim(), System.Globalization.CultureInfo.InvariantCulture);

            Console.WriteLine($"Original price: {originalPrice}");

            var checkoutBtn = Page.Locator("#checkout-button");
            await checkoutBtn.ClickAsync();
            await Page.WaitForURLAsync("**/checkout", new PageWaitForURLOptions { Timeout = 10000 });

            await Page.Locator("#first-name").FillAsync("John");
            await Page.Locator("#last-name").FillAsync("Smith");
            await Page.Locator("#email").FillAsync("john.smith@example.com");
            await Page.Locator("#address").FillAsync("123 Main Street");
            await Page.Locator("#city").FillAsync("New York");
            await Page.Locator("#postal-code").FillAsync("10001");

            var discountInput = Page.Locator("#discount-code");
            await discountInput.FillAsync("SAVE20");

            var applyBtn = Page.Locator("#apply-discount");
            await applyBtn.ClickAsync();

            // wait for discount to be applied in UI
            await Page.Locator(".discount-applied").WaitForAsync(new LocatorWaitForOptions { Timeout = 10000 });

            var finalPriceElement = Page.Locator(".final-price");
            var finalPriceText = (await finalPriceElement.InnerTextAsync()) ?? "0";
            var finalPrice = Decimal.Parse(finalPriceText.Replace("$", "").Replace(",", "").Trim(), System.Globalization.CultureInfo.InvariantCulture);

            Console.WriteLine($"Final price: {finalPrice}");

            var expectedPrice = Decimal.Round(originalPrice * 0.8m, 2);

            Assert.That(finalPrice, Is.EqualTo(expectedPrice));

            var discountBadge = Page.Locator(".discount-badge");
            await discountBadge.WaitForAsync(new LocatorWaitForOptions { Timeout = 5000 });
            var badgeText = await discountBadge.InnerTextAsync();
            Assert.AreEqual("-20%", badgeText);

            await Page.Locator("#payment-method-card").ClickAsync();
            await Page.Locator("#card-number").FillAsync("4111111111111111");
            await Page.Locator("#card-expiry").FillAsync("12/25");
            await Page.Locator("#card-cvc").FillAsync("123");

            var placeOrderBtn = Page.Locator("#place-order");
            await placeOrderBtn.ClickAsync();

            await Page.WaitForURLAsync("**/order-confirmation", new PageWaitForURLOptions { Timeout = 20000 });

            var successMsg = Page.Locator(".success-message");
            await successMsg.WaitForAsync(new LocatorWaitForOptions { Timeout = 5000 });
            var successText = await successMsg.InnerTextAsync();
            Assert.IsTrue(successText.Contains("Thank you for your order"));
        }
    }
}
