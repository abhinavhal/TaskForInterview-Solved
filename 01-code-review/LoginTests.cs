using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using System;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace EcommerceTests
{
    [TestFixture]
    public class LoginTests : PageTest
    {
        // read from env with sensible defaults to avoid hardcoded values
        private readonly string baseUrl = Environment.GetEnvironmentVariable("ECOM_BASE_URL") ?? "https://example-shop.com";
        private readonly string email = Environment.GetEnvironmentVariable("ECOM_TEST_EMAIL") ?? "test@example.com";
        private readonly string password = Environment.GetEnvironmentVariable("ECOM_TEST_PASSWORD") ?? "Password123!";

        [SetUp]
        public async Task SetUpTest()
        {
            // ensure a clean start for each test
            await Page.Context.ClearCookiesAsync();
        }

        [Test]
        public async Task UserCanLoginWithValidCredentials()
        {
            await Page.GotoAsync(baseUrl + "/login", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });

            await DoLogin(email, password);

            // wait for navigation to dashboard
            await Page.WaitForURLAsync("**/dashboard", new PageWaitForURLOptions { Timeout = 10000 });

            Assert.That(Page.Url, Does.Contain("/dashboard"));

            var userName = await Page.Locator(".user-name").InnerTextAsync();
            Assert.AreEqual("Test User", userName);
        }

        [Test]
        public async Task LoginFailsWithInvalidPassword()
        {
            await Page.GotoAsync(baseUrl + "/login", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });

            await DoLogin(email, "wrongpassword");

            var error = Page.Locator(".error-message");
            await error.WaitForAsync(new LocatorWaitForOptions { Timeout = 5000 });
            var text = await error.InnerTextAsync();
            Assert.IsNotEmpty(text);
            Assert.IsTrue(Regex.IsMatch(text, "invalid|incorrect|failed", RegexOptions.IgnoreCase));
        }

        [Test]
        public async Task LoginFailsWithEmptyFields()
        {
            await Page.GotoAsync(baseUrl + "/login", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });

            await Page.Locator("button").ClickAsync();

            var emailError = Page.Locator("#email-error");
            var passwordError = Page.Locator("#password-error");

            await Task.WhenAll(
                emailError.WaitForAsync(new LocatorWaitForOptions { Timeout = 3000 }),
                passwordError.WaitForAsync(new LocatorWaitForOptions { Timeout = 3000 })
            );

            Assert.IsTrue(await emailError.IsVisibleAsync());
            Assert.IsTrue(await passwordError.IsVisibleAsync());
        }

        private async Task DoLogin(string e, string p)
        {
            var emailField = Page.Locator("#email");
            var passwordField = Page.Locator("#password");
            await emailField.FillAsync(e);
            await passwordField.FillAsync(p);
            await Page.Locator("button").ClickAsync();
        }

        [Test]
        public async Task RememberMeCheckboxWorks()
        {
            await Page.GotoAsync(baseUrl + "/login", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            await Page.Locator("#email").FillAsync(email);
            await Page.Locator("#password").FillAsync(password);
            await Page.Locator("#remember-me").CheckAsync();
            await Page.Locator("button").ClickAsync();

            await Page.WaitForURLAsync("**/dashboard", new PageWaitForURLOptions { Timeout = 10000 });

            // close and open new page to ensure persistence
            await Page.CloseAsync();
            var newPage = await Page.Context.NewPageAsync();
            await newPage.GotoAsync(baseUrl + "/dashboard", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });

            Assert.That(newPage.Url, Does.Contain("/dashboard"));
        }

        [Test]
        public async Task UserCanLogout()
        {
            await Page.GotoAsync(baseUrl + "/login", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            await DoLogin(email, password);
            await Page.WaitForURLAsync("**/dashboard", new PageWaitForURLOptions { Timeout = 10000 });

            await Page.Locator(".logout-button").ClickAsync();
            await Page.WaitForURLAsync("**/login", new PageWaitForURLOptions { Timeout = 5000 });

            Assert.That(Page.Url, Does.Contain("/login"));
        }

        [Test]
        public async Task PasswordFieldShouldBeMasked()
        {
            await Page.GotoAsync(baseUrl + "/login", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            var type = await Page.Locator("#password").GetAttributeAsync("type");
            Assert.AreEqual("password", type);
        }

        [Test]
        public async Task ForgotPasswordLinkWorks()
        {
            await Page.GotoAsync(baseUrl + "/login", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            await Page.Locator("a[href*='forgot-password']").ClickAsync();
            await Page.WaitForURLAsync("**/forgot-password", new PageWaitForURLOptions { Timeout = 5000 });
            Assert.That(Page.Url, Does.Contain("forgot-password"));
        }

        [Test]
        public async Task SqlInjectionAttemptShouldFail()
        {
            await Page.GotoAsync(baseUrl + "/login", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
            await DoLogin("admin' OR '1'='1", "admin' OR '1'='1");
            await Page.WaitForURLAsync("**/login", new PageWaitForURLOptions { Timeout = 5000 });
            Assert.That(Page.Url, Does.Contain("/login"));
        }

        [TearDown]
        public async Task Cleanup()
        {
            // nothing special
        }
    }
}
