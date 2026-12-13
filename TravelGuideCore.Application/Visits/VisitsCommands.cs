using System;
using TravelGuideCore.Application.Abstractions;
using TravelGuideCore.Domain.VisitImages;
using TravelGuideCore.Domain.VisitModels;

namespace TravelGuideCore.Application.Visits;

//ვიზიტისა და მისი სურათის ჩაწერა, რომელსაც CLI და ვებ-აპი ერთნაირად იყენებენ. თითო მეთოდი ცვლილებას მაშინვე
//ინახავს და ახალ ჩანაწერს მისი იდენტიფიკატორით აბრუნებს. ლოკაციის, მოტოციკლისა და ვიზიტის არსებობას
//გამომძახებელი ამოწმებს (VisitsQueries), თორემ ბაზა გარე გასაღების შეცდომას დააბრუნებს
public sealed class VisitsCommands
{
    private readonly ITravelGuideApplicationDbContext _context;

    public VisitsCommands(ITravelGuideApplicationDbContext context)
    {
        _context = context;
    }

    public VisitModel CreateVisit(int locationId, int motorcycleId, DateTime visitDate, string? comment)
    {
        var visit = new VisitModel
        {
            LocationId = locationId, MotorcycleId = motorcycleId, VisitDate = visitDate, Comment = comment
        };
        _context.Visits.Add(visit);
        _context.SaveChanges();
        return visit;
    }

    //ბაზაში მხოლოდ ფაილის სახელი ინახება; ფაილი სურათების საქაღალდეშია, რომელიც CLI-სა და ვებ-აპს საერთო აქვთ.
    //ერთ ვიზიტს ერთი სახელის ორი სურათი ვერ ექნება (უნიკალური ინდექსი VisitId, FileName)
    public VisitImage AddVisitImage(int visitId, string fileName)
    {
        var visitImage = new VisitImage { VisitId = visitId, FileName = fileName };
        _context.VisitImages.Add(visitImage);
        _context.SaveChanges();
        return visitImage;
    }
}
