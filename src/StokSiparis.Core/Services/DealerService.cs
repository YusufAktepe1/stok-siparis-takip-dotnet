using Microsoft.EntityFrameworkCore;
using StokSiparis.Core.Data;
using StokSiparis.Core.Entities;
using StokSiparis.Core.Exceptions;

namespace StokSiparis.Core.Services;

public class DealerService(AppDbContext db)
{
    public async Task<List<DealerDto>> GetAllAsync(string? search, bool includeInactive, CancellationToken ct = default)
    {
        var query = db.Dealers.AsNoTracking().AsQueryable();

        if (!includeInactive)
            query = query.Where(d => d.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(d => d.Name.Contains(term) || d.City.Contains(term) || d.TaxNumber.Contains(term));
        }

        return await query
            .OrderBy(d => d.Name)
            .Select(d => new DealerDto(d.Id, d.Name, d.City, d.Phone, d.TaxNumber, d.IsActive))
            .ToListAsync(ct);
    }

    public async Task<DealerDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var dealer = await db.Dealers.AsNoTracking().SingleOrDefaultAsync(d => d.Id == id, ct)
                     ?? throw new NotFoundException($"{id} numaralı bayi bulunamadı.");
        return dealer.ToDto();
    }

    public async Task<DealerDto> CreateAsync(DealerSaveRequest request, CancellationToken ct = default)
    {
        await EnsureTaxNumberIsFreeAsync(request.TaxNumber, exceptId: null, ct);

        var dealer = new Dealer();
        Apply(dealer, request);
        db.Dealers.Add(dealer);
        await db.SaveChangesAsync(ct);
        return dealer.ToDto();
    }

    public async Task<DealerDto> UpdateAsync(int id, DealerSaveRequest request, CancellationToken ct = default)
    {
        var dealer = await db.Dealers.SingleOrDefaultAsync(d => d.Id == id, ct)
                     ?? throw new NotFoundException($"{id} numaralı bayi bulunamadı.");

        await EnsureTaxNumberIsFreeAsync(request.TaxNumber, exceptId: id, ct);
        Apply(dealer, request);
        await db.SaveChangesAsync(ct);
        return dealer.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var dealer = await db.Dealers.SingleOrDefaultAsync(d => d.Id == id, ct)
                     ?? throw new NotFoundException($"{id} numaralı bayi bulunamadı.");

        if (await db.Orders.AnyAsync(o => o.DealerId == id, ct))
            throw new BusinessRuleException(
                $"'{dealer.Name}' bayisinin siparişleri var, silinemez. Bunun yerine pasif yapabilirsiniz.");

        db.Dealers.Remove(dealer);
        await db.SaveChangesAsync(ct);
    }

    private async Task EnsureTaxNumberIsFreeAsync(string taxNumber, int? exceptId, CancellationToken ct)
    {
        var tax = taxNumber.Trim();
        if (await db.Dealers.AnyAsync(d => d.TaxNumber == tax && d.Id != exceptId, ct))
            throw new ConflictException($"'{tax}' vergi numaralı bir bayi zaten var.");
    }

    private static void Apply(Dealer dealer, DealerSaveRequest request)
    {
        dealer.Name = request.Name.Trim();
        dealer.City = request.City.Trim();
        dealer.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        dealer.TaxNumber = request.TaxNumber.Trim();
        dealer.IsActive = request.IsActive;
    }
}
