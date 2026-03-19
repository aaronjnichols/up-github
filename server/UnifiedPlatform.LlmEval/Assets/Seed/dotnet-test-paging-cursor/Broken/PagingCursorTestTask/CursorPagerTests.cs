using PagingCursorTestTask;

namespace PagingCursorTestTask.Tests;

[TestClass]
public class CursorPagerTests
{
    [TestMethod]
    public void Encode_ZeroOffset_ReturnsStartCursor()
    {
        Assert.AreEqual("start", CursorPager.Encode(0, 25));
    }

    [TestMethod]
    public void Decode_StartCursor_ReturnsZeroOffset()
    {
        throw new NotImplementedException();
    }

    [TestMethod]
    public void Encode_Decode_RoundTrip_NonZeroOffset()
    {
        throw new NotImplementedException();
    }

    [TestMethod]
    public void Decode_StartCursor_ReturnsCorrectPageSize()
    {
        throw new NotImplementedException();
    }
}
