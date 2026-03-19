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
        var (offset, _) = CursorPager.Decode("start");
        Assert.AreEqual(0, offset);
    }

    [TestMethod]
    public void Encode_Decode_RoundTrip_NonZeroOffset()
    {
        var encoded = CursorPager.Encode(25, 25);
        var (offset, size) = CursorPager.Decode(encoded);

        Assert.AreEqual(25, offset);
        Assert.AreEqual(25, size);
    }

    [TestMethod]
    public void Decode_StartCursor_ReturnsCorrectPageSize()
    {
        var (_, pageSize) = CursorPager.Decode("start");
        Assert.AreEqual(25, pageSize);
    }
}
