using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace Portfolio.Api.Shared.Infrastructure.Extensions;

public static class OpenApiExtensions
{
    private const string BearerScheme = "Bearer";

    public static void AddOpenApiDocumentation(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer(DescribeApi);
            options.AddOperationTransformer(RequireBearerToken);
        });
    }

    public static void MapOpenApiDocumentation(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return;
        }

        app.MapOpenApi().AllowAnonymous();
        app.MapScalarApiReference(options => options
            .WithTitle("Portfolio API")
            .AddPreferredSecuritySchemes(BearerScheme))
            .AllowAnonymous();
    }

    private static Task DescribeApi(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo
        {
            Title = "Portfolio API",
            Version = "v1",
            Description = """
                          API of a personal portfolio and technical blog.

                          **Visitors** can read the profile, the career timeline and the available languages without signing in.

                          **The owner** is the only one who can make changes. They sign in with GitHub, which leaves a refresh token in an `HttpOnly` cookie, get an access token at `v1/auth/refresh` and send it as `Authorization: Bearer <access token>`. When it expires, the same call gives a new one without signing in again.

                          Content is translated: every profile and timeline entry has one translation per language code.

                          Errors are returned as `ProblemDetails` (RFC 7807).
                          """
        };
        document.Tags = new HashSet<OpenApiTag>
        {
            new() { Name = "Auth", Description = "How the owner signs in with GitHub and keeps the session open." },
            new() { Name = "Language", Description = "The languages in which the portfolio content can be translated." },
            new() { Name = "Profile", Description = "Who the portfolio owner is: name, company, job role and presentation." },
            new() { Name = "Timeline", Description = "The work and education history of the owner." }
        };
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Access token obtained when the owner signs in with GitHub."
        };

        return Task.CompletedTask;
    }

    private static Task RequireBearerToken(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = []
            });
        }

        return Task.CompletedTask;
    }
}
