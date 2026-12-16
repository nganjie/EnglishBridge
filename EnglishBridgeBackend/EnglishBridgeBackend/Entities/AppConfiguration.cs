using System;
using System.Collections.Generic;
using System.Text;

namespace EnglishBridgeBackend.Entities;

public class AppConfiguration
{
    public Database Database { get; set; } = null!;
    public Sentry Sentry { get; set; } = null!;
    public JwtSettings JwtSettings { get; set; } = null!;
    public SwaggerSetting Swagger { get; set; } = null!;
    public DefaultSettings DefaultSettings { get; set; } = null!;

}

public class Database
{
    public string ConnectionString { get; set; } = null!;
}

public class Sentry
{
    public string Dsn { get; set; } = null!;
    public bool Debug { get; set; }
    public string Env { get; set; } = null!;
    public string Rate { get; set; } = null!;
}

/// <summary>
/// Configuration settings for JWT authentication
/// </summary>
public class JwtSettings
{
    /// <summary>
    /// Secret key for signing JWT tokens (minimum 32 characters)
    /// </summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>
    /// Token issuer (who creates the token)
    /// </summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// Token audience (who can use the token)
    /// </summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Access token expiration time in minutes
    /// </summary>
    public int ExpirationInMinutes { get; set; } = 60;

    /// <summary>
    /// Refresh token expiration time in days
    /// </summary>
    public int RefreshTokenExpirationInDays { get; set; } = 7;
}






public class DefaultSettings
{
    public Guid CountryId { get; set; }
    public Guid CurrencyId { get; set; }
    public string CorsOrigins { get; set; } = null!;
    public bool AutoAssignCustomerManager { get; set; }
    public string? AdminPassword { get; set; }
    public string? AdminPhone { get; set; }
    public string? AdminEmail { get; set; }
    public string? CurrentClientAppVersion { get; set; }
    public string FrontendBaseUrl { get; set; } = "http://localhost:4200";

    /// <summary>
    /// Absolute base URL the API is reachable at from outside the browser — emails
    /// and SMS need a URL that resolves from a recipient's mail client. Leave
    /// empty to disable tracking injection (pixel + link rewrite); the endpoints
    /// still exist, but nothing is injected into outgoing email bodies.
    /// Example: <c>"https://ssp.example.com"</c> (no trailing slash).
    /// </summary>
    public string? TrackingBaseUrl { get; set; }

    /// <summary>
    /// Shared secret used to derive the AES-GCM key for OrganizationPaymentCredential.AccessToken.
    /// MUST be identical between BcaApi and CoreApi (and never logged). Inject via pipeline secret.
    /// </summary>
    public string? CredentialEncryptionKey { get; set; }
}

public class SwaggerSetting
{
    public bool ShowSwagger { get; set; }
    public string Version { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string LicenseUrl { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string TeamName { get; set; } = null!;
    public string TermsOfServiceUrl { get; set; } = null!;
}

public class SmtpSettings
{
    public string Host { get; set; } = null!;
    public string UserName { get; set; } = null!;
    public string Password { get; set; } = null!;
    public bool UseCredential { get; set; }
}
public class RabbitConfiguration
{
    public string Host { get; set; } = null!;
    public int Port { get; set; }
    public string User { get; set; } = null!;
    public string Password { get; set; } = null!;
    public string Prefix { get; set; } = null!;
    public string VirtualHost { get; set; } = null!;
    public bool UseSsl { get; set; }
    public string Exchange { get; set; } = null!;
    public string NotificationQueue { get; set; } = null!;
    public string GenerateArgonQueue { get; set; } = null!;
    public string MobilePushNotificationQueue { get; set; } = null!;
    public string UpdatesQueue { get; set; } = null!;


}
