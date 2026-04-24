using Application.Common.Responses;
using FluentAssertions;

namespace Test.Application.Common;

public class ResponseAndPagingTests
{
    [Fact]
    public void ApiResponse_Ok_sets_success_and_data()
    {
        var r = ApiResponse<int>.Ok(42);
        r.Success.Should().BeTrue();
        r.Data.Should().Be(42);
        r.Errors.Should().BeEmpty();
    }

    [Fact]
    public void ApiResponse_Fail_sets_errors()
    {
        var r = ApiResponse<string>.Fail(["a", "b"]);
        r.Success.Should().BeFalse();
        r.Errors.Should().HaveCount(2);
    }

    [Theory]
    [InlineData(10, 0, 0)]
    [InlineData(10, 100, 10)]
    [InlineData(10, 28, 3)]
    public void PagedResult_TotalPages_matches_expected(int pageSize, int totalRecords, int expectedPages)
    {
        var p = new PagedResult<int>
        {
            PageSize = pageSize,
            TotalRecords = totalRecords,
            PageNumber = 1
        };
        p.TotalPages.Should().Be(expectedPages);
    }
}
