using CoffeeBreak.Domain.Interfaces.Repositories.Calendar;
using CoffeeBreak.Domain.Model.DTO.Calendar;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.Entities.Calendar;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Calendar;

public class HolidayRepository(AppDbContext context) : IHolidaysRepository
{
    public async Task<Guid> Create(HolidayRequest request, Guid createdById, CancellationToken cancellationToken)
    {
        await EnsureDate(null, request, cancellationToken);
        var entity = new Holiday { Id = Guid.NewGuid(), CreatedAt = DateTime.UtcNow, CreatedById = createdById };
        Apply(entity, request);
        context.Holidays.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task Update(Guid Id, HolidayRequest request, Guid updatedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        entity.EnsureVersion(request.Version);
        await EnsureDate(Id, request, cancellationToken);
        Apply(entity, request);
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedById = updatedById;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task Delete(Guid Id, Guid deletedById, CancellationToken cancellationToken)
    {
        var entity = await Find(Id, cancellationToken);
        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        entity.DeletedById = deletedById;
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<HolidayShort>> GetAll(ListQuery query, CancellationToken cancellationToken)
    {
        query.RequireScope();
        var items = context.Holidays.AsNoTracking().Where(x => !x.IsDeleted);
        if (query.Term is { } term)
            items = items.Where(x => x.Name.Contains(term));

        // Por data, salvo quando pedem a ordem pelo nome.
        var ordered = (query.Sort?.ToLowerInvariant(), query.Descending) switch
        {
            ("name", false) => items.OrderBy(x => x.Name).ThenBy(x => x.Date),
            ("name", true) => items.OrderByDescending(x => x.Name).ThenBy(x => x.Date),
            (_, true) => items.OrderByDescending(x => x.Date),
            _ => items.OrderBy(x => x.Date)
        };

        return await ordered
            .Select(x => new HolidayShort { Id = x.Id, Date = x.Date, Name = x.Name, IsActive = x.IsActive })
            .ToPage(query, cancellationToken);
    }

    public async Task<HolidayResponse?> GetById(Guid Id, CancellationToken cancellationToken)
        => await context.Holidays.AsNoTracking()
            .Where(x => x.Id == Id && !x.IsDeleted)
            .Select(x => new HolidayResponse
            {
                Id = x.Id,
                Date = x.Date,
                Name = x.Name,
                IsActive = x.IsActive,
                Version = x.RowVersion,
                CreatedAt = x.CreatedAt,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName,
                UpdatedAt = x.UpdatedAt,
                UpdatedByName = x.UpdatedBy == null ? null : x.UpdatedBy!.FirstName + " " + x.UpdatedBy!.LastName
            })
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<Holiday> Find(Guid id, CancellationToken cancellationToken)
        => await context.Holidays.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Feriado não encontrado.");

    private Task EnsureDate(Guid? id, HolidayRequest request, CancellationToken cancellationToken)
    {
        var date = request.Date!.Value;
        return context.Holidays.Forbid(x => x.Id != id && x.Date == date && !x.IsDeleted,
            "Já existe um feriado nesta data.", cancellationToken);
    }

    private static void Apply(Holiday entity, HolidayRequest request)
    {
        entity.Date = request.Date!.Value;
        entity.Name = request.Name.Trim();
        entity.IsActive = request.IsActive;
    }
}
