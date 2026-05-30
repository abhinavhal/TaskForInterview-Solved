# Environment Verification Checklist

## For Task 03 Only (Full-Stack Integration) 

Before running `dotnet test 03-full-stack-integration/tests/FullStackTests.csproj`, verify:

### 1. PostgreSQL Database Schema ✓
Verify your `testshop` database has these tables with matching column names:

```sql
-- Check orders table
SELECT column_name, data_type FROM information_schema.columns 
WHERE table_name = 'orders' ORDER BY ordinal_position;

-- Expected columns:
-- order_id (uuid or varchar)
-- customer_email (varchar)
-- original_amount (decimal/numeric)
-- discount_amount (decimal/numeric)
-- final_amount (decimal/numeric)
-- promotion_code (varchar, nullable)
-- status (varchar, nullable)
-- created_at (timestamp)
```

```sql
-- Check audit_log table
SELECT column_name, data_type FROM information_schema.columns 
WHERE table_name = 'audit_log' ORDER BY ordinal_position;

-- Expected columns:
-- audit_id (serial/integer)
-- promotion_id (uuid or varchar, nullable)
-- order_id (uuid or varchar)
-- discount_applied (decimal/numeric)
-- used_at (timestamp)
```

### 2. API Endpoints
Test these endpoints are accessible:

```powershell
# Health check
Invoke-RestMethod -Uri "http://localhost:3000/health"

# Create promotion (should return 200/201 with promotionId)
$promo = @{
    code = "TEST123"
    discountType = "PERCENTAGE"
    discountValue = 25
    category = "ELECTRONICS"
    maxUses = 10
    validFrom = (Get-Date).ToString("o")
    validUntil = (Get-Date).AddHours(4).ToString("o")
} | ConvertTo-Json

Invoke-RestMethod -Uri "http://localhost:3000/admin/promotions" `
    -Method POST `
    -Headers @{"Content-Type"="application/json"} `
    -Body $promo
```

### 3. UI Selectors
Verify these HTML elements exist on your checkout page:

```html
<!-- Input fields -->
<input id="promo-code" />
<button id="apply-promo">Apply</button>

<!-- Price displays -->
<span class="original-price">$1000.00</span>
<span class="discount-amount">$250.00</span>
<span class="final-price">$750.00</span>

<!-- Status indicators -->
<div class="discount-applied">Discount Applied</div>
<div class="discount-badge">-20%</div>

<!-- Order completion -->
<button id="place-order">Place Order</button>
<span class="order-number">ORD-12345</span>
<div class="success-message">Thank you for your order</div>

<!-- Error handling -->
<div class="error-message" style="display: none;">Error text</div>
```

### 4. If Selectors Don't Match
Update `CheckoutPage.cs` with your actual selectors:

```csharp
// Example: if your promo input has class instead of id
private ILocator PromoCodeInput => _page.Locator(".promo-input");

// Or if using data-testid
private ILocator PromoCodeInput => _page.Locator("[data-testid='promo-code']");
```

### 5. If Table Names Don't Match
Update `DatabaseHelper.cs` SQL queries:

```csharp
// Example: if your table is named "customer_orders" instead of "orders"
public Order GetOrderById(string orderId)
{
    using var cmd = _connection.CreateCommand();
    cmd.CommandText = @"SELECT ... FROM customer_orders WHERE order_id = @id";
    // ...
}
```

### 6. If API Endpoint Paths Differ
Update `ApiClient.cs` paths:

```csharp
// Example: if your endpoint is /api/promotions instead of /admin/promotions
public async Task<PromotionResponse> CreatePromotionAsync(object promotionData)
{
    var res = await _httpClient.PostAsync("/api/promotions", content);
    // ...
}
```

---

## For Task 01 & 02 - Optional Environment Variables

### Task 01 Variables (Optional, Defaults Provided)
```
ECOM_BASE_URL = "https://example-shop.com"        # Default used if not set
ECOM_TEST_EMAIL = "test@example.com"              # Default used if not set
ECOM_TEST_PASSWORD = "Password123!"               # Default used if not set
```

### Task 02 Variables (Optional, Defaults Provided)
```
STAGING_BASE_URL = "https://staging.example-shop.com"  # Default used if not set
```

---

## Quick Fix: If Database Connection Fails

```csharp
// In PromotionFlowTests.cs Setup(), you can override the values:

// Option 1: Environment variables take precedence
// No code change needed - just set env vars

// Option 2: Hardcode for local development (not recommended for production)
_apiClient = new ApiClient(Environment.GetEnvironmentVariable("API_BASE_URL") ?? "http://localhost:3000");
_dbHelper = new DatabaseHelper(
    Environment.GetEnvironmentVariable("DB_HOST") ?? "localhost",
    int.Parse(Environment.GetEnvironmentVariable("DB_PORT") ?? "5432"),
    Environment.GetEnvironmentVariable("DB_NAME") ?? "testshop",
    Environment.GetEnvironmentVariable("DB_USER") ?? "testuser",
    Environment.GetEnvironmentVariable("DB_PASS") ?? "testpass"
);
```

---

## Validation Steps

After making any environment-specific changes, verify:

1. **Compilation:**
   ```bash
   dotnet build 03-full-stack-integration/tests/FullStackTests.csproj
   ```

2. **Connection Test (manual):**
   ```powershell
   # Run a quick connectivity test
   $conn = New-Object Npgsql.NpgsqlConnection("Host=localhost;Port=5432;Database=testshop;Username=testuser;Password=testpass")
   $conn.Open()
   Write-Host "DB Connected!"
   $conn.Close()
   ```

3. **API Test (manual):**
   ```powershell
   # Test API is reachable
   $result = Invoke-WebRequest -Uri "http://localhost:3000/health" -Method GET
   Write-Host "API Status: $($result.StatusCode)"
   ```

4. **Selector Verification (manual):**
   - Open your checkout page in browser
   - Open DevTools (F12)
   - Run in console:
     ```javascript
     console.log("PromoCode:", document.querySelector("#promo-code"));
     console.log("Apply Btn:", document.querySelector("#apply-promo"));
     console.log("Original Price:", document.querySelector(".original-price"));
     console.log("Final Price:", document.querySelector(".final-price"));
     console.log("Success Msg:", document.querySelector(".success-message"));
     ```
   - If any return `null`, you need to update the selectors

---

## Running Tests After Verification

Once everything is verified:

```powershell
# Test connection
dotnet test 03-full-stack-integration/tests/FullStackTests.csproj -v normal --logger "console;verbosity=detailed"

# Or just run specific test
dotnet test 03-full-stack-integration/tests/FullStackTests.csproj --filter "TestFullPromotionFlowHappyPath" -v normal
```

---

**Note:** Tasks 01 and 02 require NO environment verification - they use defaults and should work immediately after installing .NET SDK.

Only Task 03 requires matching your actual database schema, API endpoints, and UI selectors.
