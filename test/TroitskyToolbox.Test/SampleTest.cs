namespace TroitskyToolbox.Test;

public class SampleTest
{
    [Fact]
    public void AssertTrue()
    {
        Assert.True(true);
    }

    [Fact]
    public void AssertDoubleTwo()
    {
        Assert.Equal(2 + 2, 4);
    }
}
