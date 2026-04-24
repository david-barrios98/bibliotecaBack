using Application.Common.Responses;
using FluentAssertions;

namespace Test.Application.Common;

public class PaginationRequestTests
{
    [Fact]
    public void PageSize_zero_or_negative_defaults_to_10()
    {
        var p = new PaginationRequest();
        p.PageSize = -1;
        p.PageSize.Should().Be(10);

        var p2 = new PaginationRequest();
        p2.PageSize = 0;
        p2.PageSize.Should().Be(10);
    }

    [Fact]
    public void PageSize_above_max_caps_at_50()
    {
        var p = new PaginationRequest();
        p.PageSize = 200;
        p.PageSize.Should().Be(50);
    }

    [Fact]
    public void Normal_page_size_is_kept()
    {
        var p = new PaginationRequest();
        p.PageSize = 25;
        p.PageSize.Should().Be(25);
    }
}
