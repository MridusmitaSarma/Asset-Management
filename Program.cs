using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ITAssetManagement.Data;
using ITAssetManagement.Areas.Identity.Data;

var builder = WebApplication.CreateBuilder(args);

// DB
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity 
builder.Services.AddIdentity<ITAssetManagementUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();


// Customize post-login redirect based on role
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";

    // Force all logins to go through Home/Index for role-based routing
    options.Events.OnSigningIn = context =>
    {
        return Task.CompletedTask;
    };
});

// Override Identity's default redirect behavior
builder.Services.Configure<Microsoft.AspNetCore.Identity.IdentityOptions>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
});

// MVC
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

//Notification 
builder.Services.AddSignalR();

var app = builder.Build();

// ROLE + BOOTSTRAP ADMIN CREATION
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ITAssetManagementUser>>();
    var configuration = services.GetRequiredService<IConfiguration>();

    // Create roles if they don't exist
    string[] roles = { "Admin", "User" };
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    // Bootstrap the first admin if no admin exists
    var existingAdmins = await userManager.GetUsersInRoleAsync("Admin");
    if (existingAdmins.Count == 0)
    {
        var bootstrapEmail = configuration["BootstrapAdmin:Email"];
        var bootstrapPassword = configuration["BootstrapAdmin:InitialPassword"];
        var bootstrapEmpId = configuration["BootstrapAdmin:EmpId"];
        var bootstrapEmpName = configuration["BootstrapAdmin:EmpName"];
        var bootstrapDept = configuration["BootstrapAdmin:Department"];

        if (!string.IsNullOrEmpty(bootstrapEmail) && !string.IsNullOrEmpty(bootstrapPassword))
        {
            var admin = new ITAssetManagementUser
            {
                UserName = bootstrapEmail,
                Email = bootstrapEmail,
                EmailConfirmed = true,
                Emp_Id = bootstrapEmpId,
                Emp_Name = bootstrapEmpName,
                Department = bootstrapDept
            };

            var result = await userManager.CreateAsync(admin, bootstrapPassword);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Admin");
            }
        }
    }
}



// Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

//Notification Hub endpoint
app.MapHub<ITAssetManagement.Hubs.NotificationHub>("/notificationHub");

// Disable public registration - users are created by admin only
app.MapGet("/Identity/Account/Register", context =>
{
    context.Response.Redirect("/Identity/Account/Login");
    return Task.CompletedTask;
});

app.Run();