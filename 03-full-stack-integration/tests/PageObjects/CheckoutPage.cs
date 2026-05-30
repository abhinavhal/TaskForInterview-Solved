using Microsoft.Playwright;
using System.Globalization;
using System.Threading.Tasks;
using NUnit.Framework;

namespace EcommerceTests.PageObjects
{
    public class CheckoutPage
    {
        private readonly IPage _page;
        private readonly string _baseUrl;

        private ILocator PromoCodeInput => _page.Locator("#promo-code");
        private ILocator ApplyPromoButton => _page.Locator("#apply-promo");
        private ILocator OriginalPrice => _page.Locator(".original-price");
        private ILocator DiscountAmount => _page.Locator(".discount-amount");
        private ILocator FinalPrice => _page.Locator(".final-price");
        private ILocator PlaceOrderButton => _page.Locator("#place-order");
        private ILocator OrderNumber => _page.Locator(".order-number");
        private ILocator SuccessMessage => _page.Locator(".success-message");
        private ILocator ErrorMessage => _page.Locator(".error-message");

        public CheckoutPage(IPage page, string baseUrl)
        {
            _page = page;
            _baseUrl = baseUrl?.TrimEnd('/');
        }

        public async Task NavigateAsync()
        {
            var url = string.IsNullOrEmpty(_baseUrl) ? "/checkout" : $"{_baseUrl}/checkout";
            await _page.GotoAsync(url, new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        }

        public async Task ApplyPromoCodeAsync(string code)
        {
            await PromoCodeInput.FillAsync(code);
            await ApplyPromoButton.ClickAsync();
            // wait for either discount or error to appear
            await Task.WhenAny(
                _page.WaitForSelectorAsync(".discount-amount", new PageWaitForSelectorOptions { Timeout = 5000 }),
                _page.WaitForSelectorAsync(".error-message", new PageWaitForSelectorOptions { Timeout = 5000 })
            );
        }

        public async Task<decimal> GetOriginalPriceAsync()
        {
            var txt = (await OriginalPrice.InnerTextAsync())?.Trim();
            return ParsePrice(txt);
        }

        public async Task<decimal> GetDiscountAmountAsync()
        {
            var txt = (await DiscountAmount.InnerTextAsync())?.Trim();
            return ParsePrice(txt);
        }

        public async Task<decimal> GetFinalPriceAsync()
        {
            var txt = (await FinalPrice.InnerTextAsync())?.Trim();
            return ParsePrice(txt);
        }

        public async Task VerifyDiscountApplied(decimal expectedDiscount)
        {
            var actual = await GetDiscountAmountAsync();
            Assert.AreEqual(expectedDiscount, actual, 0.01m, "Discount amount did not match expected value");
        }

        public async Task<string> PlaceOrderAsync()
        {
            await PlaceOrderButton.ClickAsync();
            await _page.WaitForSelectorAsync(".order-number", new PageWaitForSelectorOptions { Timeout = 10000 });
            var orderText = (await OrderNumber.InnerTextAsync())?.Trim();
            return orderText;
        }

        public async Task<bool> IsErrorDisplayedAsync()
        {
            return await ErrorMessage.IsVisibleAsync();
        }

        public async Task<string> GetErrorMessageAsync()
        {
            return (await ErrorMessage.InnerTextAsync())?.Trim();
        }

        private decimal ParsePrice(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0m;
            // remove currency symbols and whitespace
            var cleaned = "";
            foreach (var c in text)
            {
                if (char.IsDigit(c) || c == '.' || c == '-') cleaned += c;
            }
            if (string.IsNullOrEmpty(cleaned)) return 0m;
            return decimal.Parse(cleaned, CultureInfo.InvariantCulture);
        }
    }
}
