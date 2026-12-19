using Clinic.Api.Auth;
using Clinic.Api.Configuration;
using Clinic.Api.Data;
using Clinic.Api.Interfaces;
using Clinic.Api.Middleware;
using Clinic.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("ClinicDb")
    ?? throw new InvalidOperationException("Connection string 'ClinicDb' was not configured.");

var tokenService = new JwtTokenService(builder.Configuration);
builder.Services.AddDbContext<ClinicDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<EntityBusinessRules>();
builder.Services.AddScoped(typeof(ICrudService<>), typeof(CrudService<>));
builder.Services.AddScoped<IUserRoleService, UserRoleService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IVisitService, VisitService>();
builder.Services.AddScoped<IDeviceMonitoringService, DeviceMonitoringService>();
builder.Services.AddScoped<ITechnicalAlertService, TechnicalAlertService>();
builder.Services.AddScoped<IMaintenanceWorkflowService, MaintenanceWorkflowService>();
builder.Services.AddScoped<IRoomUtilizationService, RoomUtilizationService>();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IAdministrationService, AdministrationService>();
builder.Services.AddSingleton(tokenService);
builder.Services.AddClinicJwtAuthentication(tokenService);
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .RequireRole("Admin")
        .Build();
});
builder.Services.AddControllers();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header
    });
    options.OperationFilter<BearerSecurityOperationFilter>();
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Clinic API v1");
        options.RoutePrefix = "swagger";
    });
}

if (!string.IsNullOrWhiteSpace(builder.Configuration["Bootstrap:AdminEmail"]) ||
    !string.IsNullOrWhiteSpace(builder.Configuration["Bootstrap:AdminPassword"]))
{
    await AdminBootstrapper.SeedConfiguredAdministratorAsync(app.Services, builder.Configuration);
}

app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<BusinessRuleExceptionMiddleware>();

app.MapControllers();

app.Run();
