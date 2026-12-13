using System;
using System.Collections.Generic;
using TravelGuideCore.Application.RecommendedVisits;
using Xunit;

namespace TravelGuideCore.Tests.RecommendedVisits;

// Only GetMaxRoadTime is tested here: it needs no database. The queries need the real TravelGuideDbContext, so
// their tests are in TravelGuideDbPart.Tests; TravelGuideCore must not reference TravelGuideDbPart, which itself
// depends on TravelGuideCore.
public sealed class RecommendedVisitsQueriesTests
{
    private static readonly TimeSpan OneHour = TimeSpan.FromHours(1);
    private static readonly TimeSpan TwoHours = TimeSpan.FromHours(2);
    private static readonly TimeSpan ThreeHours = TimeSpan.FromHours(3);

    [Fact]
    public void GetMaxRoadTime_ReturnsTheSmallestTimeAboveTheMinimum()
    {
        // Arrange
        List<TimeSpan> minDistanceTimes = [ThreeHours, OneHour, TwoHours];

        // Act
        TimeSpan result = RecommendedVisitsQueries.GetMaxRoadTime(minDistanceTimes, OneHour);

        // Assert
        Assert.Equal(TwoHours, result);
    }

    [Fact]
    public void GetMaxRoadTime_WhenNoTimeIsAboveTheMinimum_ReturnsMaxValue()
    {
        // Arrange
        List<TimeSpan> minDistanceTimes = [OneHour, TwoHours];

        // Act
        TimeSpan result = RecommendedVisitsQueries.GetMaxRoadTime(minDistanceTimes, TwoHours);

        // Assert
        Assert.Equal(TimeSpan.MaxValue, result);
    }

    [Fact]
    public void GetMaxRoadTime_WhenThereAreNoTimes_ReturnsMaxValue()
    {
        // Act
        TimeSpan result = RecommendedVisitsQueries.GetMaxRoadTime([], TimeSpan.Zero);

        // Assert
        Assert.Equal(TimeSpan.MaxValue, result);
    }
}
