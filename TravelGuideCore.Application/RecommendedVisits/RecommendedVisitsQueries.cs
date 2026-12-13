using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TravelGuideCore.Application.Abstractions;
using TravelGuideCore.Domain;
using TravelGuideCore.Domain.FromPointModels;
using TravelGuideCore.Domain.LocationModels;
using TravelGuideCore.Domain.PlacesByLocations;
using TravelGuideCore.Domain.RouteDistanceModels;

namespace TravelGuideCore.Application.RecommendedVisits;

//რეკომენდებული ვიზიტების სიის მოთხოვნები, რომლებსაც CLI და ვებ-აპი ერთნაირად იყენებენ
public sealed class RecommendedVisitsQueries
{
    private readonly ITravelGuideApplicationDbContext _context;

    public RecommendedVisitsQueries(ITravelGuideApplicationDbContext context)
    {
        _context = context;
    }

    //მინიმალური გზის დროების ცნობარი ზრდადობით — სიის გზის დროის ინტერვალები მისგან იქმნება
    public List<TimeSpan> GetMinDistanceTimes()
    {
        return [.. _context.MinDistanceTimes.Select(s => s.MinDistanceTime).Order()];
    }

    //არჩეული მინიმალური დროის ინტერვალის ზედა ზღვარი — ცნობარის მომდევნო (უფრო დიდი) მნიშვნელობა;
    //თუ ასეთი არ არის, ზედა ზღვარი არ აქვს (TimeSpan.MaxValue)
    public static TimeSpan GetMaxRoadTime(IEnumerable<TimeSpan> minDistanceTimes, TimeSpan minRoadTime)
    {
        List<TimeSpan> upList = [.. minDistanceTimes.Where(x => x > minRoadTime)];
        return upList.Count > 0 ? upList.Min() : TimeSpan.MaxValue;
    }

    public List<PlaceByLocation> GetNearestPlaces(LocationModel startLocation, int skip, int take, TimeSpan minRoadTime,
        TimeSpan maxRoadTime, int maxVisitsCount, EOrderVisitsBy orderVisitsBy)
    {
        //საწყისი წერტილი Locations ცხრილის ჩანაწერია: კოორდინატები საჰაერო მანძილს სჭირდება, იდენტიფიკატორი —
        //RouteDistances-ში დათვლილი მარშრუტების მოსაძებნად
        int startLocationId = startLocation.LocationId;
        double latitude = startLocation.Latitude;
        double longitude = startLocation.Longitude;

        //გრძედის გრადუსი განედის გრადუსზე მოკლეა, ამიტომ გრძედის სხვაობა განედის კოსინუსით სწორდება
        double cosLatitude = Math.Cos(latitude * Math.PI / 180);

        //თითო ჩანაწერი ადგილი-ლოკაციის ბმულია — მრავალლოკაციიანი ადგილი სიაში იმდენჯერ ჩნდება, რამდენი
        //ლოკაციაც აქვს (ულოკაციო ადგილი ბმულების გარეშე თავისთავად გამოირიცხება). ადგილის ნავიგაციები
        //ქვემენიუს საინფორმაციო პუნქტებისთვის იტვირთება, Locations — პუნქტის სახელში ლოკაციის რიგითი
        //ნომრის დასათვლელად (მხოლოდ ბმულები, სხვა ლოკაციების კოორდინატები საჭირო არ არის).
        //მისამართის სტატუსი (UrlModel.State) განზრახ არ მოწმდება — ლოკაციიანი ყველა ადგილი მონაწილეობს.
        //AsSplitQuery: რამდენიმე კოლექციის ერთ SQL-ში ჩატვირთვა მწკრივებს კარტეზიულად ამრავლებს —
        //თითო კოლექცია ცალკე მოთხოვნით იტვირთება (Skip/Take-ისთვის საჭირო ცალსახა დალაგება ქვემოთ უკვე დგას)
        IQueryable<PlaceByLocation> placeLocationsQuery = _context.PlacesByLocations.Include(i => i.LocationNavigation)
            .Include(i => i.PlaceNavigation).ThenInclude(t => t.BestSeasons).ThenInclude(t => t.MonthNavigation)
            .Include(i => i.PlaceNavigation).ThenInclude(t => t.Tags).ThenInclude(t => t.TagNavigation)
            .Include(i => i.PlaceNavigation).ThenInclude(t => t.Distances).ThenInclude(t => t.FromPointNavigation)
            .Include(i => i.PlaceNavigation).ThenInclude(t => t.Locations).Include(i => i.PlaceNavigation)
            .ThenInclude(t => t.RegionNavigation).Include(i => i.PlaceNavigation)
            .ThenInclude(t => t.MunicipalityNavigation).Include(i => i.PlaceNavigation)
            .ThenInclude(t => t.UrlNavigation).AsSplitQuery();

        //მინიმალური გზის დროის მოთხოვნისას რჩება მხოლოდ ის ლოკაციები, რომლებამდეც დათვლილი გზის დრო
        //ზღვარს აღწევს. მარშრუტი საწყისი და საბოლოო ლოკაციების იდენტიფიკატორებით იძებნება — RouteDistances
        //ორივე ბოლოს Locations ცხრილის ჩანაწერით ინახავს. დაუთვლელ ლოკაციას შესაბამისი ჩანაწერი არ აქვს და
        //განზრახ გამოირიცხება, სანამ საწყისი წერტილის რედაქტორის Calculate Distances არ დაითვლის
        if (minRoadTime > TimeSpan.Zero)
        {
            placeLocationsQuery = placeLocationsQuery.Where(w => _context.RouteDistances.Any(rd =>
                rd.StartLocationId == startLocationId && rd.EndLocationId == w.LocationId &&
                rd.RoadTime >= minRoadTime));
        }

        if (maxRoadTime < TimeSpan.MaxValue)
        {
            placeLocationsQuery = placeLocationsQuery.Where(w => _context.RouteDistances.Any(rd =>
                rd.StartLocationId == startLocationId && rd.EndLocationId == w.LocationId &&
                rd.RoadTime <= maxRoadTime));
        }

        //რჩება მხოლოდ ის ლოკაციები, რომლებზეც დაფიქსირებული ვიზიტების რაოდენობა მოთხოვნილ მაქსიმუმს
        //არ აღემატება — ვიზიტი ლოკაციაზეა და ფილტრიც ლოკაციაზეა, ამიტომ მრავალლოკაციიანი ადგილის
        //მოუნახულებელი ლოკაციები სიაში რჩება მაშინაც, როცა მისი სხვა ლოკაცია უკვე ნანახია.
        //0-ის მოთხოვნისას მხოლოდ მოუნახულებელი ლოკაციები რჩება
        placeLocationsQuery = placeLocationsQuery.Where(w =>
            _context.Visits.Count(c => c.LocationId == w.LocationId) <= maxVisitsCount);

        //თითო ბმულს დალაგების ნიშნები ერთვის: საჰაერო მანძილის კვადრატი (ფესვის ამოღება რიგითობას არ
        //ცვლის) და საწყისი ლოკაციიდან ამ ლოკაციამდე დათვლილი მარშრუტი — დაუთვლელისთვის null. მარშრუტი
        //ლოკაციების იდენტიფიკატორებით იძებნება, როგორც ზემოთ გზის დროის ფილტრში
        var placeLocationsWithRoutes = placeLocationsQuery.Select(s => new
        {
            PlaceByLocation = s,
            AirDistanceSquare =
                (s.LocationNavigation.Latitude - latitude) * (s.LocationNavigation.Latitude - latitude) +
                (s.LocationNavigation.Longitude - longitude) * cosLatitude *
                (s.LocationNavigation.Longitude - longitude) * cosLatitude,
            Route = _context.RouteDistances.FirstOrDefault(rd =>
                rd.StartLocationId == startLocationId && rd.EndLocationId == s.LocationId)
        });

        //პარამეტრებში არჩეული ნიშნით დალაგება. გზის დროით ან გზის მანძილით დალაგებისას დაუთვლელი
        //მარშრუტის ლოკაციები სიის ბოლოში გადადის (სანამ Calculate Distances არ დაითვლის), თანაბარ
        //მნიშვნელობებს კი საჰაერო მანძილი წყვეტს; დანარჩენი (AirDistance) საჰაერო მანძილით ლაგდება
        var orderedQuery = orderVisitsBy switch
        {
            EOrderVisitsBy.RoadTime => placeLocationsWithRoutes.OrderBy(o => o.Route == null)
                .ThenBy(o => o.Route!.RoadTime).ThenBy(o => o.AirDistanceSquare),
            EOrderVisitsBy.RoadDistance => placeLocationsWithRoutes.OrderBy(o => o.Route == null)
                .ThenBy(o => o.Route!.RoadDistance).ThenBy(o => o.AirDistanceSquare),
            _ => placeLocationsWithRoutes.OrderBy(o => o.AirDistanceSquare)
        };

        //სია პორციებად იტვირთება (Skip/Take → OFFSET/FETCH), ამიტომ დალაგება ცალსახა უნდა იყოს —
        //თანაბარი მნიშვნელობებისას PlaceId+LocationId წყვეტს, თორემ ჩანაწერი ორ პორციაში მოხვდებოდა
        //ან საერთოდ გამორჩებოდა
        return
        [
            .. orderedQuery.ThenBy(o => o.PlaceByLocation.PlaceId).ThenBy(o => o.PlaceByLocation.LocationId).Skip(skip)
                .Take(take).Select(s => s.PlaceByLocation)
        ];
    }

    public Dictionary<int, int> GetVisitCountsByLocationIds(List<int> locationIds)
    {
        //ერთი მოთხოვნით ითვლება, თითო ლოკაციაზე რამდენი ვიზიტია დაფიქსირებული — უვიზიტო ლოკაცია
        //ლექსიკონში საერთოდ არ ჩნდება და გამომძახებელმა ნულად უნდა აღიქვას
        return _context.Visits.Where(w => locationIds.Contains(w.LocationId)).GroupBy(g => g.LocationId)
            .Select(s => new { LocationId = s.Key, Count = s.Count() })
            .ToDictionary(k => k.LocationId, v => v.Count);
    }

    //სიის საწყისი წერტილები: მხოლოდ მდებარეობიანი საწყისი წერტილები (მარშრუტები მხოლოდ მათგან ითვლება),
    //სახელით დალაგებული. ჩანაწერები ცვლილებისთვის არ იტვირთება
    public List<FromPointModel> GetFromPointsWithLocation()
    {
        return
        [
            .. _context.FromPoints.AsNoTracking().Include(i => i.LocationNavigation)
                .Where(w => w.LocationNavigation != null).OrderBy(o => o.Name).ThenBy(o => o.FromPointId)
        ];
    }

    //საწყისი წერტილის მდებარეობა სიის მოთხოვნისთვის; null, თუ ასეთი წერტილი არ არის ან მდებარეობა არ აქვს
    public LocationModel? GetFromPointLocation(int fromPointId)
    {
        return _context.FromPoints.AsNoTracking().Where(w => w.FromPointId == fromPointId)
            .Select(s => s.LocationNavigation).SingleOrDefault();
    }

    //საწყისი ლოკაციიდან მოცემულ ლოკაციებამდე დათვლილი მარშრუტები საბოლოო ლოკაციის იდენტიფიკატორით
    //(GetNearestPlaces ჩანაწერებს უბრუნებს და არა გზის დროს/მანძილს). დაუთვლელი მარშრუტის ლოკაცია
    //ლექსიკონში არ ჩნდება; წყვილი (საწყისი, საბოლოო) უნიკალურია, ამიტომ გასაღები არ მეორდება
    public Dictionary<int, RouteDistanceModel> GetRouteDistances(int startLocationId, List<int> endLocationIds)
    {
        return _context.RouteDistances.AsNoTracking()
            .Where(w => w.StartLocationId == startLocationId && endLocationIds.Contains(w.EndLocationId))
            .ToDictionary(k => k.EndLocationId);
    }
}
