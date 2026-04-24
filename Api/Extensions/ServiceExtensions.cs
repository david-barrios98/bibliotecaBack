using System.Reflection;
using System.Text;
using Application.Common.Auth;
using Application.Common.Responses;
using Infrastructure.Services.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.OpenApi;
using System.Net;

namespace Api.Extensions
{
    public static class ServiceExtensions
    {
        public static IServiceCollection AddPresentation(this IServiceCollection services)
        {
            services.AddControllers(options =>
            {
                // Por defecto: todos los endpoints requieren autenticación.
                options.Filters.Add(new AuthorizeFilter());
            }).ConfigureApiBehaviorOptions(options =>
            {
                options.InvalidModelStateResponseFactory = context =>
                {
                    var errors = context.ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList();

                    var response = ApiResponse<string>.Fail(errors);
                    return new BadRequestObjectResult(response);
                };
            });
            services.AddEndpointsApiExplorer();
            return services;
        }

        public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
        {
            services
                .AddApiVersioningExtension();

            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Biblioteca API",
                    Version = "v1",
                    Description =
                        "API REST: autores, libros (portada multipart), préstamos (incl. devolución) y reportes Dapper. " +
                        "Respuestas con envoltorio ApiResponse<T>. Versionado en ruta: /api/v1.0/..."
                });

                // JWT Bearer: habilita botón "Authorize" y envío de Authorization header
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Ingrese: Bearer {token}"
                });

                // Hace que Swagger UI adjunte automáticamente el header Authorization a endpoints protegidos
                options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
                {
                    // Importante: en este repo usamos Microsoft.OpenApi (no Models).
                    // El reference necesita el OpenApiDocument para serializar como: { "Bearer": [] }
                    [new OpenApiSecuritySchemeReference("Bearer", doc, null)] = new List<string>()
                });

                var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                if (File.Exists(xmlPath))
                    options.IncludeXmlComments(xmlPath);

                options.CustomSchemaIds(type =>
                    type.FullName?.Replace("+", ".", StringComparison.Ordinal) ?? type.Name);
            });

            return services;
        }

        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            services.AddMediatRServices();

            return services;
        }

        public static IServiceCollection AddAuth(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<JwtOptions>(configuration.GetSection("Jwt"));

            // Cache distribuida: por defecto in-memory; si hay Redis: usarlo.
            var redisConn = configuration.GetSection("Redis")["ConnectionString"];
            if (!string.IsNullOrWhiteSpace(redisConn))
            {
                services.AddStackExchangeRedisCache(o => o.Configuration = redisConn);
            }
            else
            {
                services.AddDistributedMemoryCache();
            }

            services.AddScoped<Application.Abstractions.Auth.ITokenService, TokenService>();

            var jwt = configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
            if (string.IsNullOrWhiteSpace(jwt.SigningKey))
            {
                // Permitimos levantar la app sin key en entornos no-auth, pero login fallará con mensaje claro.
                jwt.SigningKey = "MISSING_SIGNING_KEY";
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey));

            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.RequireHttpsMetadata = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwt.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwt.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = key,
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.FromSeconds(30)
                    };

                    options.Events = new JwtBearerEvents
                    {
                        OnTokenValidated = async ctx =>
                        {
                            var jti = ctx.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                            if (string.IsNullOrWhiteSpace(jti)) return;

                            var cache = ctx.HttpContext.RequestServices.GetRequiredService<IDistributedCache>();
                            if (await TokenService.IsJtiRevokedAsync(cache, jti, ctx.HttpContext.RequestAborted))
                            {
                                ctx.Fail("Token revocado.");
                                return;
                            }

                            // Single-session: solo el último login por usuario es válido.
                            var sub = ctx.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                            var sid = ctx.Principal?.FindFirst("sid")?.Value;
                            if (int.TryParse(sub, out var userId) && !string.IsNullOrWhiteSpace(sid))
                            {
                                if (!await TokenService.IsSidCurrentAsync(cache, userId, sid, ctx.HttpContext.RequestAborted))
                                {
                                    ctx.Fail("Sesión inválida (se inició sesión nuevamente).");
                                }
                            }
                        }
                        ,
                        OnChallenge = ctx =>
                        {
                            // Evita respuesta por defecto (ProblemDetails) y estandariza ApiResponse<T>
                            ctx.HandleResponse();
                            if (ctx.Response.HasStarted)
                                return Task.CompletedTask;

                            ctx.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                            ctx.Response.ContentType = "application/json";

                            var msg = string.IsNullOrWhiteSpace(ctx.ErrorDescription)
                                ? "No autenticado. Envíe un token válido en el header Authorization."
                                : ctx.ErrorDescription;

                            var response = ApiResponse<string>.Fail(new List<string> { msg });
                            return ctx.Response.WriteAsJsonAsync(response);
                        },
                        OnForbidden = ctx =>
                        {
                            if (ctx.Response.HasStarted)
                                return Task.CompletedTask;

                            ctx.Response.StatusCode = (int)HttpStatusCode.Forbidden;
                            ctx.Response.ContentType = "application/json";

                            var response = ApiResponse<string>.Fail(new List<string> { "No autorizado para este recurso." });
                            return ctx.Response.WriteAsJsonAsync(response);
                        },
                        OnAuthenticationFailed = ctx =>
                        {
                            // Token mal formado / firma inválida / expirado, etc.
                            if (ctx.Response.HasStarted)
                                return Task.CompletedTask;

                            ctx.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                            ctx.Response.ContentType = "application/json";

                            var response = ApiResponse<string>.Fail(new List<string> { "Token inválido." });
                            return ctx.Response.WriteAsJsonAsync(response);
                        }
                    };
                });

            services.AddAuthorization();
            return services;
        }
    }
}