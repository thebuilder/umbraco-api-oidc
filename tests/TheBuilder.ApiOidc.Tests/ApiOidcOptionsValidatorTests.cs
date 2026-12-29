using TheBuilder.ApiOidc.Configuration;

namespace TheBuilder.ApiOidc.Tests;

public sealed class ApiOidcOptionsValidatorTests
{
    private static bool IsValid(params TrustedIssuerOptions[] issuers) =>
        new ApiOidcOptionsValidator().Validate(null, FakeIssuers.Options(issuers)).Succeeded;

    [Fact]
    public void Accepts_the_package_being_off() => Assert.True(IsValid());

    [Fact]
    public void Accepts_the_presets() => Assert.True(IsValid(FakeIssuers.Vercel(), FakeIssuers.GitHub(), FakeIssuers.GitLab(), FakeIssuers.GoogleCloud(), FakeIssuers.Azure()));

    [Fact]
    public void Requires_a_vercel_team() =>
        Assert.False(IsValid(new TrustedIssuerOptions { Preset = IssuerPreset.Vercel, Projects = ["acme-web"] }));

    [Fact]
    public void Refuses_a_vercel_team_url_in_place_of_the_slug() =>
        Assert.False(IsValid(new TrustedIssuerOptions { Preset = IssuerPreset.Vercel, Team = "vercel.com/acme", Projects = ["acme-web"] }));

    [Fact]
    public void Requires_a_github_owner()
    {
        var github = FakeIssuers.GitHub();
        github.Owner = null;

        Assert.False(IsValid(github));
    }

    [Fact]
    public void Refuses_a_github_repository_of_another_owner()
    {
        var github = FakeIssuers.GitHub();
        github.Repositories = ["acme/site", "other/site"];

        Assert.False(IsValid(github));
    }

    [Fact]
    public void Requires_a_gitlab_audience()
    {
        var gitlab = FakeIssuers.GitLab();
        gitlab.Audience = null;

        Assert.False(IsValid(gitlab));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://gitlab.com/acme")]
    public void Requires_a_gitlab_namespace_path(string? group)
    {
        var gitlab = FakeIssuers.GitLab();
        gitlab.Namespace = group;
        gitlab.Projects = [];

        Assert.False(IsValid(gitlab));
    }

    [Fact]
    public void Refuses_an_issuer_on_the_gitlab_and_google_presets()
    {
        var gitlab = FakeIssuers.GitLab();
        gitlab.Issuer = "https://gitlab.example.com";
        var google = FakeIssuers.GoogleCloud();
        google.Issuer = "https://accounts.google.com";

        Assert.False(IsValid(gitlab));
        Assert.False(IsValid(google));
    }

    [Fact]
    public void Refuses_a_gitlab_project_of_another_namespace()
    {
        var gitlab = FakeIssuers.GitLab();
        gitlab.Projects = ["acme/site", "other/site"];

        Assert.False(IsValid(gitlab));
    }

    [Fact]
    public void Requires_an_https_gitlab_host()
    {
        var gitlab = FakeIssuers.GitLab();
        gitlab.Host = "http://gitlab.example.com";

        Assert.False(IsValid(gitlab));
    }

    [Fact]
    public void Requires_a_google_audience()
    {
        var google = FakeIssuers.GoogleCloud();
        google.Audience = null;

        Assert.False(IsValid(google));
    }

    [Fact]
    public void Requires_a_google_service_account()
    {
        var google = FakeIssuers.GoogleCloud();
        google.ServiceAccounts = [];

        Assert.False(IsValid(google));
    }

    [Theory]
    [InlineData("someone@gmail.com")]
    [InlineData("renderer")]
    [InlineData("@acme.iam.gserviceaccount.com")]
    public void Refuses_a_google_account_that_is_not_a_service_account(string account)
    {
        var google = FakeIssuers.GoogleCloud();
        google.ServiceAccounts = [account];

        Assert.False(IsValid(google));
    }

    [Fact]
    public void Accepts_a_google_service_account_by_unique_id()
    {
        var google = FakeIssuers.GoogleCloud();
        google.ServiceAccounts = [FakeIssuers.GoogleServiceAccountId];

        Assert.True(IsValid(google));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("contoso.onmicrosoft.com")]
    public void Requires_an_azure_tenant_id(string? tenantId)
    {
        var azure = FakeIssuers.Azure();
        azure.TenantId = tenantId;

        Assert.False(IsValid(azure));
    }

    [Fact]
    public void Requires_an_azure_audience()
    {
        var azure = FakeIssuers.Azure();
        azure.Audience = null;

        Assert.False(IsValid(azure));
    }

    [Fact]
    public void Requires_an_azure_principal()
    {
        var azure = FakeIssuers.Azure();
        azure.PrincipalIds = [];

        Assert.False(IsValid(azure));
    }

    [Fact]
    public void Refuses_an_issuer_on_the_azure_preset()
    {
        var azure = FakeIssuers.Azure();
        azure.Issuer = $"https://login.microsoftonline.us/{FakeIssuers.AzureTenant}/v2.0";

        Assert.False(IsValid(azure));
    }

    [Fact]
    public void Refuses_an_azure_principal_that_is_not_an_object_id()
    {
        var azure = FakeIssuers.Azure();
        azure.PrincipalIds = ["/subscriptions/123/resourceGroups/web/providers/Microsoft.ManagedIdentity/userAssignedIdentities/renderer"];

        Assert.False(IsValid(azure));
    }

    [Fact]
    public void Requires_claims_on_a_custom_issuer() =>
        Assert.False(IsValid(new TrustedIssuerOptions { Issuer = "https://accounts.google.com", Audience = "https://cms.example.com" }));

    /// <summary>Refs on Vercel is the likely one: it reads as "only main", and used to let every branch in.</summary>
    [Fact]
    public void Refuses_a_setting_that_belongs_to_another_preset()
    {
        var vercel = FakeIssuers.Vercel();
        vercel.Refs = ["refs/heads/main"];
        var github = FakeIssuers.GitHub();
        github.Projects = ["site"];
        var google = FakeIssuers.GoogleCloud();
        google.Environments = ["production"];

        var result = new ApiOidcOptionsValidator().Validate(null, FakeIssuers.Options([vercel, github, google]));

        Assert.Collection(
            result.Failures!,
            failure => Assert.StartsWith("ApiOidc:Issuers:0:Refs is not used by the Vercel preset", failure, StringComparison.Ordinal),
            failure => Assert.StartsWith("ApiOidc:Issuers:1:Projects is not used by the GitHubActions preset", failure, StringComparison.Ordinal),
            failure => Assert.StartsWith("ApiOidc:Issuers:2:Environments is not used by the GoogleCloud preset", failure, StringComparison.Ordinal));
    }

    [Fact]
    public void Ignores_a_blank_setting_of_another_preset()
    {
        var vercel = FakeIssuers.Vercel();
        vercel.Refs = [""];
        vercel.Owner = " ";

        Assert.True(IsValid(vercel));
    }

    [Fact]
    public void Refuses_a_required_claim_without_values()
    {
        var vercel = FakeIssuers.Vercel();
        vercel.RequiredClaims = new() { ["plan"] = [] };

        Assert.False(IsValid(vercel));
    }

    [Fact]
    public void Requires_an_https_issuer() =>
        Assert.False(IsValid(new TrustedIssuerOptions
        {
            Issuer = "http://issuer.example.com",
            Audience = "https://cms.example.com",
            RequiredClaims = new() { ["sub"] = ["x"] },
        }));
}
