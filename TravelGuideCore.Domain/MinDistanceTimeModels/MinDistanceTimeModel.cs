using System;

namespace TravelGuideCore.Domain.MinDistanceTimeModels;

//რეკომენდებული ვიზიტების სიის მინიმალური გზის დრო. სიისთვის ერთ-ერთი მნიშვნელობა ირჩევა და გზის დროის
//ინტერვალი არჩეულიდან მომდევნო (უფრო დიდ) მნიშვნელობამდე იქმნება. ერთი და იგივე დრო ორჯერ არ ინახება
public sealed class MinDistanceTimeModel
{
    public int MinDistanceTimeId { get; init; }
    public TimeSpan MinDistanceTime { get; init; }
}
