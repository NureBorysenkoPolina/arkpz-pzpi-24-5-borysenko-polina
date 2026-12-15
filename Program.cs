using Clinic.Api.Data;
using Clinic.Api.Interfaces;
using Clinic.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("ClinicDb")
    ?? throw new InvalidOperationException("Connection string 'ClinicDb' was not configured.");

builder.Services.AddDbContext<ClinicDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped(typeof(ICrudService<>), typeof(CrudService<>));
builder.Services.AddScoped<IUserRoleService, UserRoleService>();
builder.Services.AddControllers();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Clinic API v1");
        options.RoutePrefix = "swagger";
    });
}

app.MapControllers();

app.Run();
