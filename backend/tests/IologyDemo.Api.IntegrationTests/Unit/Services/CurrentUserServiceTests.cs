using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentAssertions;
using IologyDemo.Api.Services;
using IologyDemo.Domain.Users;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using Xunit;

namespace IologyDemo.Api.IntegrationTests.Unit.Services;

public sealed class CurrentUserServiceTests
{
    private static CurrentUserService BuildSut(params Claim[] claims)
    {
        ClaimsIdentity identity = new(claims, authenticationType: "Bearer");
        DefaultHttpContext httpContext = new()
        {
            User = new ClaimsPrincipal(identity),
        };
        IHttpContextAccessor accessor = Substitute.For<IHttpContextAccessor>();
        accessor.HttpContext.Returns(httpContext);
        return new CurrentUserService(accessor);
    }

    private static CurrentUserService BuildAnonymous()
    {
        IHttpContextAccessor accessor = Substitute.For<IHttpContextAccessor>();
        accessor.HttpContext.Returns(new DefaultHttpContext { User = new ClaimsPrincipal() });
        return new CurrentUserService(accessor);
    }

    [Fact]
    public void UserId_is_parsed_from_sub_claim()
    {
        Guid id = Guid.NewGuid();
        CurrentUserService sut = BuildSut(new Claim(JwtRegisteredClaimNames.Sub, id.ToString()));

        sut.UserId.Should().Be(new UserId(id));
    }

    [Fact]
    public void UserId_falls_back_to_NameIdentifier_when_sub_missing()
    {
        Guid id = Guid.NewGuid();
        CurrentUserService sut = BuildSut(new Claim(ClaimTypes.NameIdentifier, id.ToString()));

        sut.UserId.Should().Be(new UserId(id));
    }

    [Fact]
    public void UserId_is_null_for_anonymous_principal()
    {
        BuildAnonymous().UserId.Should().BeNull();
    }

    [Fact]
    public void UserId_is_null_when_sub_is_not_a_guid()
    {
        CurrentUserService sut = BuildSut(new Claim(JwtRegisteredClaimNames.Sub, "not-a-guid"));

        sut.UserId.Should().BeNull();
    }

    [Fact]
    public void Email_is_read_from_email_claim()
    {
        CurrentUserService sut = BuildSut(new Claim(JwtRegisteredClaimNames.Email, "user@example.com"));

        sut.Email.Should().Be("user@example.com");
    }

    [Theory]
    [InlineData("Admin", UserRole.Admin)]
    [InlineData("Customer", UserRole.Customer)]
    public void Role_parses_known_values(string raw, UserRole expected)
    {
        CurrentUserService sut = BuildSut(new Claim(ClaimTypes.Role, raw));

        sut.Role.Should().Be(expected);
    }

    [Fact]
    public void Role_is_null_when_value_is_unknown()
    {
        CurrentUserService sut = BuildSut(new Claim(ClaimTypes.Role, "Mystery"));

        sut.Role.Should().BeNull();
    }

    [Fact]
    public void IsAuthenticated_reflects_principal_identity()
    {
        BuildAnonymous().IsAuthenticated.Should().BeFalse();
        BuildSut(new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString())).IsAuthenticated.Should().BeTrue();
    }
}
