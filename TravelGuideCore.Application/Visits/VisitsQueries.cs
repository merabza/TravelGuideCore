using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using TravelGuideCore.Application.Abstractions;
using TravelGuideCore.Domain.MotorcycleModels;
using TravelGuideCore.Domain.VisitImages;
using TravelGuideCore.Domain.VisitModels;

namespace TravelGuideCore.Application.Visits;

//ვიზიტების, მათი სურათებისა და მოტოციკლების მოთხოვნები, რომლებსაც CLI და ვებ-აპი ერთნაირად იყენებენ.
//ჩანაწერები ცვლილებისთვის არ იტვირთება (AsNoTracking)
public sealed class VisitsQueries
{
    private readonly ITravelGuideApplicationDbContext _context;

    public VisitsQueries(ITravelGuideApplicationDbContext context)
    {
        _context = context;
    }

    //მოტოციკლები გასაღებით დალაგებული — ვიზიტის დაფიქსირებისას ერთ-ერთი ირჩევა
    public List<MotorcycleModel> GetMotorcycles()
    {
        return [.. _context.Motorcycles.AsNoTracking().OrderBy(o => o.MotorcycleKey)];
    }

    //ლოკაციის ვიზიტები სურათებით, ახლიდან ძველისკენ; ერთი დღის ვიზიტებს ბოლოს დამატებული უსწრებს.
    //ვიზიტი ლოკაციაზეა და არა ადგილზე, ამიტომ სია ლოკაციის იდენტიფიკატორით იძებნება
    public List<VisitModel> GetVisitsByLocationId(int locationId)
    {
        return
        [
            .. _context.Visits.AsNoTracking().Include(i => i.Images).Where(w => w.LocationId == locationId)
                .OrderByDescending(o => o.VisitDate).ThenByDescending(o => o.VisitId)
        ];
    }

    public bool LocationExists(int locationId)
    {
        return _context.Locations.Any(a => a.LocationId == locationId);
    }

    public bool MotorcycleExists(int motorcycleId)
    {
        return _context.Motorcycles.Any(a => a.MotorcycleId == motorcycleId);
    }

    public bool VisitExists(int visitId)
    {
        return _context.Visits.Any(a => a.VisitId == visitId);
    }

    //ვიზიტის სურათი; null, თუ ამ ვიზიტს ასეთი სურათი არ აქვს (სხვა ვიზიტის სურათი არ ბრუნდება)
    public VisitImage? GetVisitImage(int visitId, int visitImageId)
    {
        return _context.VisitImages.AsNoTracking()
            .SingleOrDefault(s => s.VisitId == visitId && s.VisitImageId == visitImageId);
    }
}
