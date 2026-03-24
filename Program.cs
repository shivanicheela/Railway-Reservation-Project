using Microsoft.EntityFrameworkCore;
using RailwayReservationNew.csproj.Data;
using RailwayReservationNew.csproj.Repositories;
using RailwayReservationNew.csproj.Repositories.Interfaces;
using RailwayReservationNew.csproj.Services;
using RailwayReservationNew.csproj.Services.Interfaces;
using System.Text;
using FluentValidation.AspNetCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Models;
using FluentValidation;
using RailwayReservationNew.csproj.Validators;
using RailwayReservationNew.csproj.DTOs;
using Microsoft.AspNetCore.Identity;
using RailwayReservationNew.csproj.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using RailwayReservationNew.Repositories;
using System.Security.Claims;
using RailwayReservationNew.csproj.Middleware; //for exception handling middleware



var builder = WebApplication.CreateBuilder(args); //create applnbuilder used to register services

 


builder.Services.AddControllers() // enables controllers
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });

// Add CORS //Allow requests from localhost:4200 to localhost:5120
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddControllers().AddFluentValidation(fv =>
{
   fv.RegisterValidatorsFromAssemblyContaining<LoginRequestDto>(); //validates dto before controller runs
    fv.RegisterValidatorsFromAssemblyContaining<SeatUpdateRequestDtoValidator>();
});
builder.Services.AddSwaggerGen();
builder.Services.AddAuthorization();   
builder.Services.AddDbContext<RailwayDbContext>(options => //connects this to sql server

    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));//uses connection string from appsettings.json this config ef core
    

    builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
    options.User.RequireUniqueEmail = true;
 
}).AddEntityFrameworkStores<RailwayDbContext>()
.AddDefaultTokenProviders();
//builder.Services.AddIdentity<ApplicationUser, IdentityRole>().AddEntityFrameworkStores<RailwayDbContext>() //enables identity handles pw hashing,user reg etc

builder.Services.AddScoped<ITrainRepository, TrainRepository>(); //dependency injection
builder.Services.AddScoped<ITicketRepository, TicketRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<ISeatAvailabilityRepository, SeatAvailabilityRepository>();

 
builder.Services.AddScoped<IJWTService, JWTService>(); //register services now controllers can use services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITrainService, TrainService>();
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<ISeatAvailabilityService, SeatAvailabilityService>();//application throws runtime error without DI,api crashes


// builder.Services.AddIdentity<ApplicationUser, IdentityRole>().AddEntityFrameworkStores<RailwayDbContext>()
// .AddDefaultTokenProviders();

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}) //jwt bearer token for authentication
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters  //token validation
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey =
            new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"])),
                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role
    };
});

  builder.Services.AddSwaggerGen(c => //swagger config enables swagger UI
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Railway Reservation System API",
        Version = "v1"
    });
 
    // JWT button in Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter token like: Bearer {your token}"
    });

   c.AddSecurityRequirement(new OpenApiSecurityRequirement //enable jwt authentication inside swagger UI
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new List<string>()
        }
    });
});



var app = builder.Build(); //build app

// Use exception handling middleware 
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Configure the HTTP request pipeline.
using(var Scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(Scope.ServiceProvider);//create roles like admin and user automatically when app starts
}
app.UseSwagger();    
app.UseSwaggerUI();
app.UseCors("AllowAngularApp"); // Enable CORS like activates cors in middleware 
app.UseAuthentication(); //identifies the user
app.UseAuthorization(); //checks permissions
app.UseHttpsRedirection(); //redirects HTTP → HTTPS for seurity
 app.MapControllers();  //maps incoming requests to controllers  
app.Run();


