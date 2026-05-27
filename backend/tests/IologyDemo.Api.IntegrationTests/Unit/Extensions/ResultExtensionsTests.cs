using FluentAssertions;
using IologyDemo.Api.Extensions;
using IologyDemo.Domain.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace IologyDemo.Api.IntegrationTests.Unit.Extensions;

public sealed class ResultExtensionsTests
{
    private sealed class StubController : ControllerBase
    {
        public StubController() => ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext(),
        };
    }

    [Theory]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest, "Validation failed")]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound, "Resource not found")]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict, "Conflict")]
    [InlineData(ErrorType.Unauthorized, StatusCodes.Status401Unauthorized, "Unauthorized")]
    [InlineData(ErrorType.Forbidden, StatusCodes.Status403Forbidden, "Forbidden")]
    [InlineData(ErrorType.Failure, StatusCodes.Status500InternalServerError, "Server error")]
    public void Each_error_type_maps_to_expected_status_and_title(ErrorType type, int expectedStatus, string expectedTitle)
    {
        Error error = new("Sample.Error", "Sample message", type);
        Result<int> failure = Result<int>.Failure(error);
        StubController controller = new();

        IActionResult result = failure.ToActionResult(controller);

        ObjectResult obj = result.Should().BeOfType<ObjectResult>().Subject;
        obj.StatusCode.Should().Be(expectedStatus);
        ProblemDetails problem = obj.Value.Should().BeOfType<ProblemDetails>().Subject;
        problem.Title.Should().Be(expectedTitle);
        problem.Detail.Should().Be("Sample message");
        problem.Extensions["code"].Should().Be("Sample.Error");
        problem.Type.Should().Be("https://iology.example/errors/Sample.Error");
    }

    [Fact]
    public void Successful_Result_T_yields_200_with_value()
    {
        Result<string> success = Result.Success("ok");
        StubController controller = new();

        IActionResult result = success.ToActionResult(controller);

        OkObjectResult ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().Be("ok");
    }

    [Fact]
    public void Successful_Result_T_with_custom_callback_invokes_it()
    {
        Result<int> success = Result.Success(42);
        StubController controller = new();

        IActionResult result = success.ToActionResult(
            controller,
            value => new CreatedResult("/x", value));

        CreatedResult created = result.Should().BeOfType<CreatedResult>().Subject;
        created.Value.Should().Be(42);
    }

    [Fact]
    public void Successful_Result_yields_204_no_content()
    {
        Result success = Result.Success();
        StubController controller = new();

        IActionResult result = success.ToActionResult(controller);

        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public void Failed_non_generic_Result_yields_proper_problem_details()
    {
        Error error = Error.NotFound("X.Gone", "Gone");
        Result failure = Result.Failure(error);
        StubController controller = new();

        IActionResult result = failure.ToActionResult(controller);

        ObjectResult obj = result.Should().BeOfType<ObjectResult>().Subject;
        obj.StatusCode.Should().Be(StatusCodes.Status404NotFound);
    }
}
