using JustReadTheInstructions;
using Xunit;

namespace JRTI.Tests
{
    public class FovRangeTests
    {
        [Theory]
        [InlineData(20f, 90f, false, 20f, 90f)]
        [InlineData(20f, 90f, true, 0.25f, 120f)]
        [InlineData(0.0001f, 60f, false, 0.25f, 60f)]
        [InlineData(30f, 150f, false, 30f, 150f)]
        [InlineData(30f, 150f, true, 0.25f, 150f)]
        [InlineData(0f, 0f, false, 0.25f, 120f)]
        [InlineData(90f, 20f, false, 0.25f, 120f)]
        public void FollowsThePartUnlessUnlocked(float partMin, float partMax, bool unlocked, float min, float max)
        {
            var range = FovRange.Of(partMin, partMax, unlocked);
            Assert.Equal(min, range.Min);
            Assert.Equal(max, range.Max);
        }

        [Fact]
        public void EqualBoundsCannotZoom()
        {
            var range = FovRange.Of(60f, 60f, unlocked: false);
            Assert.True(range.IsFixed);
            Assert.Equal(60f, range.Clamp(10f));
            Assert.Equal(60f, range.Clamp(100f));
            Assert.False(FovRange.Of(60f, 60f, unlocked: true).IsFixed);
        }
    }
}
