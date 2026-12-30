// 2026-12-04 14:45 rewritten: coreERP = jsERP rewritten with Inertia (ASP.NET Core MVC + Vue 3 + Vite)
//   - Controllers return Inertia.Render("Page/Name", props) instead of View()
//   - Vue pages are in ClientApp/Pages, built by Vite (npm run dev / npm run build)
using coreERP.Filters;
using coreERP.Services;
using InertiaCore;
using InertiaCore.Extensions;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// ---------- MVC + global filters ----------
builder.Services.AddControllersWithViews(options =>
{
    // Check the anti-forgery token on every POST (the token is sent by Inertia, see the middleware below)
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

    // Before an Inertia page is sent: add menu, user, page title, rights and messages (Filters/InertiaShareFilter.cs)
    options.Filters.Add<InertiaShareFilter>();
});

// ---------- Inertia ----------
builder.Services.AddInertia(options =>
{
    options.RootView = "~/Views/App.cshtml"; // the only Razor page: it loads the Vue app
});

// Vite helper: dev = load files from the Vite dev server (wwwroot/hot), publish = wwwroot/build/manifest.json
builder.Services.AddViteHelper(options =>
{
    options.PublicDirectory = "wwwroot";
    options.BuildDirectory = "build";
});

// ---------- Anti-forgery ----------
// Inertia reads the cookie "XSRF-TOKEN" and sends it back in the header "X-XSRF-TOKEN"
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
});

// ---------- Database repositories (Dapper) ----------
builder.Services.AddScoped<ErpRepository>();
builder.Services.AddScoped<RoleRepository>();
builder.Services.AddScoped<GroupSecurityRepository>();
builder.Services.AddScoped<RoleGroupRepository>();
builder.Services.AddScoped<ComPayRepository>();
builder.Services.AddScoped<ObjectRepository>();   // 2026-12-15 14:30 added: 物件基本資料
builder.Services.AddScoped<BankRepository>();     // 2026-12-18 11:00 added: 銀行基本設定
builder.Services.AddScoped<PurchaseRepository>(); // 2026-12-18 16:00 added: 採購申請
builder.Services.AddScoped<FlowRepository>();     // 2026-12-18 16:00 added: 簽核
builder.Services.AddScoped<FlowSettingRepository>(); // 2026-12-21 10:30 added: 簽核設定
builder.Services.AddScoped<CodeRepository>();     // 2026-12-22 15:00 added: 共用選單設定
builder.Services.AddScoped<SaleRepository>();     // 2026-12-22 17:00 added: 出貨申請
builder.Services.AddScoped<FormClassRepository>(); // 2026-12-24 18:00 added: 表單物件分類設定
builder.Services.AddScoped<RightsService>();
builder.Services.AddScoped<MenuService>();

// ---------- Cookie login ----------
builder.Services.AddAuthentication("ErpCookie").AddCookie("ErpCookie", option =>
{
    option.LoginPath = "/Login";
    option.Cookie.Name = "coreERP.Auth";
    option.ExpireTimeSpan = TimeSpan.FromDays(30);
    option.Events.OnRedirectToLogin = context =>
    {
        // Inertia request (sent by Vue, header X-Inertia): 409 + X-Inertia-Location
        // = tell Inertia to open the login page with a full page load
        if (context.Request.Headers.ContainsKey("X-Inertia"))
        {
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            context.Response.Headers["X-Inertia-Location"] = context.RedirectUri;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }
        return Task.CompletedTask;
    };
});

var app = builder.Build();

// ---------- HTTP request pipeline ----------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseInertia();

// 2026-12-04 17:35 added: asset version = time of wwwroot/build/manifest.json (changes after "npm run build").
// When it changes, Inertia reloads the whole page once, so the browser gets the new JS / CSS.
Inertia.Version(() =>
{
    string manifest = Path.Combine(app.Environment.WebRootPath, "build", "manifest.json");
    if (File.Exists(manifest))
    {
        return File.GetLastWriteTimeUtc(manifest).Ticks.ToString();
    }
    return null;
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Give the browser a new anti-forgery token on every GET (after UseAuthentication: the token belongs to the login user)
app.Use(async (context, next) =>
{
    if (HttpMethods.IsGet(context.Request.Method))
    {
        IAntiforgery antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
        AntiforgeryTokenSet tokens = antiforgery.GetAndStoreTokens(context);
        context.Response.Cookies.Append("XSRF-TOKEN", tokens.RequestToken ?? "", new CookieOptions
        {
            HttpOnly = false,  // JavaScript (Inertia) must read it
            SameSite = SameSiteMode.Strict
        });
    }
    await next();
});

// Start page is Login
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Index}/{id?}");

app.Run();
