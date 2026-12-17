using Zwemclub.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

builder.Services.AddDbContext<ZwemclubContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("LocalDBConnection")
        ?? throw new InvalidOperationException("ConnectionStrings:LocalDBConnection ontbreekt.")));

builder.Services.AddIdentity<Gebruiker, IdentityRole>(options =>
    options.Tokens.PasswordResetTokenProvider = "WachtwoordReset")
    .AddEntityFrameworkStores<ZwemclubContext>()
    .AddDefaultTokenProviders()
    .AddTokenProvider<WachtwoordResetTokenProvider<Gebruiker>>("WachtwoordReset")
    .AddSignInManager<CustomSignInManager>();

builder.Services.Configure<WachtwoordResetTokenOptions>(options =>
    options.TokenLifespan = TimeSpan.FromDays(1));

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IMailSjabloonService, MailSjabloonService>();
builder.Services.AddScoped<IInschrijvingBevestigingMailService, InschrijvingBevestigingMailService>();
builder.Services.AddScoped<ICarpoolMailService, CarpoolMailService>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Gebruiker/Login";
    options.AccessDeniedPath = "/Home/ToegangGeweigerd";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    {
        options.ValidationInterval = TimeSpan.Zero;
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await DemoWachtwoordSeeder.SeedAsync(app.Services, app.Configuration);
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
