// The branded 500 page: a plain string with inline styles, so it needs
// nothing from Umbraco, the database or wwwroot to show.
const string ErrorPageHtml = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Something went wrong | Clean Bean</title>
<meta name="robots" content="noindex">
</head>
<body style="margin:0;background:#f2efe6;color:#17203f;font-family:'Hanken Grotesk',system-ui,-apple-system,'Segoe UI',sans-serif;min-height:100vh;display:flex;align-items:center;justify-content:center;">
<main style="max-width:480px;padding:48px 32px;text-align:center;">
  <svg xmlns="http://www.w3.org/2000/svg" viewBox="-8 -8 216 136" width="64" height="40" aria-hidden="true" style="display:block;margin:0 auto 24px;">
    <rect x="0" y="0" width="150" height="26" rx="3" fill="#17203f"/>
    <rect x="8" y="30" width="134" height="26" rx="3" fill="#17203f"/>
    <rect x="16" y="60" width="118" height="26" rx="3" fill="#e29caa"/>
    <rect x="24" y="90" width="102" height="30" rx="3" fill="#17203f"/>
    <path d="M150 46 C 195 46, 195 90, 150 90" stroke="#17203f" stroke-width="10" fill="none" stroke-linecap="round"/>
  </svg>
  <p style="margin:0 0 12px;font-weight:700;font-size:12px;letter-spacing:.18em;text-transform:uppercase;color:#962c41;">Clean Bean</p>
  <h1 style="margin:0 0 16px;font-weight:800;font-size:32px;letter-spacing:-.01em;">Something went wrong.</h1>
  <p style="margin:0;font-size:16px;line-height:1.6;color:#3a4360;">Sorry, the site hit an unexpected error. Please try again in a moment, or head back to <a href="/" style="color:#962c41;">the home page</a>.</p>
</main>
</body>
</html>
""";

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

#if DEBUG
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
#endif

bool debugMode = builder.Configuration.GetValue<bool>("Umbraco:CMS:Hosting:Debug");

builder.CreateUmbracoBuilder()
    .AddBackOffice()
    .AddWebsite()
    .AddComposers()
    .Build();

WebApplication app = builder.Build();

if (debugMode)
{
    app.UseDeveloperExceptionPage();
}
else
{
    // Without this, an error with debug off is an empty white page.
    app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";
        // The exception handler clears response headers set earlier in the
        // pipeline, so the two cheap protections are re-applied here (the
        // page's inline styles rule out re-sending the CSP pair).
        context.Response.Headers.XContentTypeOptions = "nosniff";
        context.Response.Headers.XFrameOptions = "DENY";
        await context.Response.WriteAsync(ErrorPageHtml);
    }));
}

await app.BootUmbracoAsync();


app.UseUmbraco()
    .WithMiddleware(u =>
    {
        u.UseBackOffice();
        u.UseWebsite();
    })
    .WithEndpoints(u =>
    {
        u.UseBackOfficeEndpoints();
        u.UseWebsiteEndpoints();
    });

await app.RunAsync();
