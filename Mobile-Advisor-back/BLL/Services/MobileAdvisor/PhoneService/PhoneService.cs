using BLL.Common;
using BLL.DTOs.MobileAdvisor;
using BLL.Validation;
using DAL.Data;
using DAL.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text.RegularExpressions;

namespace BLL.Services.MobileAdvisor;

/// <summary>
/// Defines or implements the application operations for phone Service, coordinating validation, business rules, and data access.
/// </summary>
public class PhoneService(AppDbContext dbContext) : IPhoneService
{
    /// <summary>
    /// Executes the list Active Phones Async operation for phone Service.
    /// </summary>
    public async Task<ServiceResponse<List<PhoneDto>>> ListActivePhonesAsync(decimal? maxBudget = null, string? brand = null, bool? isNew = null)
    {
        var query = dbContext.Phones.Where(p => p.IsActive);

        if (maxBudget.HasValue)
            query = query.Where(p => p.IndicativePrice <= maxBudget.Value);

        if (!string.IsNullOrWhiteSpace(brand))
            query = query.Where(p => p.Brand.ToLower().Contains(brand.Trim().ToLower()));

        if (isNew.HasValue)
            query = query.Where(p => p.IsNew == isNew.Value);

        var phones = await query.OrderBy(p => p.IndicativePrice).ToListAsync();
        return ServiceResponse<List<PhoneDto>>.Success(phones.Select(MapToDto).ToList());
    }

    /// <summary>
    /// Executes the recommend Phones Async operation for phone Service.
    /// </summary>
    public async Task<ServiceResponse<List<PhoneDto>>> RecommendPhonesAsync(
        decimal budget,
        IReadOnlyCollection<string>? needs = null
    )
    {
        if (budget < 0.01m || budget > 100_000_000m)
            return ServiceResponse<List<PhoneDto>>.Failure(
                StatusCodes.Status400BadRequest,
                "Budget must be greater than zero and no more than 100,000,000."
            );

        var phones = await dbContext.Phones
            .Where(p => p.IsActive && p.IndicativePrice <= budget)
            .ToListAsync();

        var selectedNeeds = needs?
            .Select(need => need.Trim().ToLowerInvariant())
            .Where(need => need is "camera" or "gaming" or "battery" or "performance" or "display" or "storage" or "daily-use")
            .Distinct()
            .ToArray() ?? [];

        List<Phone> recommendations;
        if (selectedNeeds.Length == 0)
        {
            recommendations = phones
                .OrderByDescending(phone => phone.IndicativePrice)
                .ThenBy(phone => phone.Brand)
                .Take(5)
                .ToList();
        }
        else
        {
            var metrics = selectedNeeds.ToDictionary(
                need => need,
                need => phones.ToDictionary(phone => phone.Id, phone => GetNeedScore(phone, need))
            );

            recommendations = phones
                .Select(phone => new
                {
                    Phone = phone,
                    PreferenceScore = selectedNeeds.Sum(need =>
                    {
                        var values = metrics[need].Values;
                        var minimum = values.Min();
                        var maximum = values.Max();
                        if (maximum == minimum)
                            return 1m;

                        return (metrics[need][phone.Id] - minimum) / (maximum - minimum);
                    }),
                })
                .OrderByDescending(item => item.PreferenceScore)
                .ThenByDescending(item => item.Phone.IndicativePrice / budget)
                .ThenBy(item => item.Phone.Brand)
                .Take(5)
                .Select(item => item.Phone)
                .ToList();
        }

        return ServiceResponse<List<PhoneDto>>.Success(recommendations.Select(MapToDto).ToList());
    }

    private static decimal GetNeedScore(Phone phone, string need)
    {
        var ramGb = GetUnitValue(phone.Ram, "GB");
        var storageGb = GetUnitValue(phone.Storage, "GB");
        if (storageGb == 0)
            storageGb = GetUnitValue(phone.Storage, "TB") * 1024m;

        var batteryMah = GetUnitValue(phone.Battery, "mAh");
        var chargingWatts = GetUnitValue(phone.Battery, "W");
        var refreshRate = GetUnitValue(phone.Display, "Hz");
        var processorScore = GetProcessorScore(phone.Processor);

        return need switch
        {
            "camera" => GetUnitValue(phone.Camera, "MP")
                + (phone.Camera.Contains("OIS", StringComparison.OrdinalIgnoreCase) ? 25m : 0m)
                + (phone.Camera.Contains("telephoto", StringComparison.OrdinalIgnoreCase) ? 15m : 0m),
            "gaming" => processorScore * 2m + ramGb * 8m + refreshRate / 5m,
            "battery" => batteryMah + chargingWatts * 10m,
            "performance" => processorScore * 2m + ramGb * 10m,
            "display" => refreshRate
                + (phone.Display.Contains("AMOLED", StringComparison.OrdinalIgnoreCase)
                    ? 30m
                    : phone.Display.Contains("OLED", StringComparison.OrdinalIgnoreCase) ? 20m : 0m),
            "storage" => storageGb,
            "daily-use" => ramGb * 10m + batteryMah / 200m + refreshRate / 2m + processorScore,
            _ => 0m,
        };
    }

    private static decimal GetUnitValue(string? value, string unit)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0m;

        var matches = Regex.Matches(
            value,
            $@"(\d+(?:[.,]\d+)?)\s*{Regex.Escape(unit)}",
            RegexOptions.IgnoreCase
        );
        return matches
            .Select(match => decimal.TryParse(
                match.Groups[1].Value.Replace(',', '.'),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var amount
            ) ? amount : 0m)
            .DefaultIfEmpty(0m)
            .Max();
    }

    private static decimal GetProcessorScore(string? processor)
    {
        if (string.IsNullOrWhiteSpace(processor))
            return 0m;

        var normalized = processor.ToLowerInvariant();
        if (normalized.Contains("snapdragon"))
        {
            var snapdragonModel = Regex.Match(normalized, @"snapdragon\s*(\d+)");
            if (!snapdragonModel.Success || !decimal.TryParse(snapdragonModel.Groups[1].Value, out var snapdragonTier))
                return 50m;

            if (snapdragonTier >= 100m)
                snapdragonTier /= 100m;
            return 40m + snapdragonTier * 5m;
        }

        var modelNumber = Regex.Match(normalized, @"\d+");
        if (!modelNumber.Success || !decimal.TryParse(modelNumber.Value, out var model))
            return 50m;

        if (normalized.Contains("dimensity"))
            return 45m + model / 200m;
        if (normalized.Contains("apple") || normalized.Contains("bionic"))
            return 40m + model * 3m;
        if (normalized.Contains("exynos"))
            return 40m + model / 50m;

        return 50m + Math.Min(model / 100m, 30m);
    }

    /// <summary>
    /// Executes the compare Phones Async operation for phone Service.
    /// </summary>
    public async Task<ServiceResponse<List<PhoneDto>>> ComparePhonesAsync(ComparePhonesDto dto)
    {
        var phones = await dbContext.Phones
            .Where(p => p.IsActive && dto.PhoneIds.Contains(p.Id))
            .ToListAsync();

        if (phones.Count != dto.PhoneIds.Distinct().Count())
            return ServiceResponse<List<PhoneDto>>.Failure(ServiceResponseStatusCodes.BadRequest, ServiceResponseMessages.OneOrMorePhonesAreNotFoundOrArchived);

        return ServiceResponse<List<PhoneDto>>.Success(phones.Select(MapToDto).ToList());
    }

    /// <summary>
    /// Creates phone Async as part of the phone Service workflow.
    /// </summary>
    public async Task<ServiceResponse<PhoneDto>> CreatePhoneAsync(UpsertPhoneDto dto)
    {
        var priceError = CommonValidation.RequireNonNegative<PhoneDto>(dto.IndicativePrice, "Price cannot be negative.");
        if (priceError is not null)
            return priceError;

        var phone = new Phone
        {
            Brand = dto.Brand.Trim(),
            Model = dto.Model.Trim(),
            IndicativePrice = dto.IndicativePrice,
            Currency = dto.Currency.Trim(),
            Processor = dto.Processor.Trim(),
            Ram = dto.Ram.Trim(),
            Storage = dto.Storage.Trim(),
            Camera = dto.Camera.Trim(),
            Battery = dto.Battery.Trim(),
            Display = dto.Display.Trim(),
            SpecsSummary = dto.SpecsSummary.Trim(),
            IsNew = dto.IsNew,
            IsActive = dto.IsActive
        };

        dbContext.Phones.Add(phone);
        await dbContext.SaveChangesAsync();
        return ServiceResponse<PhoneDto>.Success(MapToDto(phone));
    }

    /// <summary>
    /// Updates phone Async as part of the phone Service workflow.
    /// </summary>
    public async Task<ServiceResponse<PhoneDto>> UpdatePhoneAsync(int id, UpsertPhoneDto dto)
    {
        var priceError = CommonValidation.RequireNonNegative<PhoneDto>(dto.IndicativePrice, "Price cannot be negative.");
        if (priceError is not null)
            return priceError;

        var phone = await dbContext.Phones.FirstOrDefaultAsync(p => p.Id == id);
        if (phone is null)
            return ServiceResponse<PhoneDto>.Failure(ServiceResponseStatusCodes.NotFound, ServiceResponseMessages.PhoneNotFound);

        phone.Brand = dto.Brand.Trim();
        phone.Model = dto.Model.Trim();
        phone.IndicativePrice = dto.IndicativePrice;
        phone.Currency = dto.Currency.Trim();
        phone.Processor = dto.Processor.Trim();
        phone.Ram = dto.Ram.Trim();
        phone.Storage = dto.Storage.Trim();
        phone.Camera = dto.Camera.Trim();
        phone.Battery = dto.Battery.Trim();
        phone.Display = dto.Display.Trim();
        phone.SpecsSummary = dto.SpecsSummary.Trim();
        phone.IsNew = dto.IsNew;
        phone.IsActive = dto.IsActive;

        await dbContext.SaveChangesAsync();
        return ServiceResponse<PhoneDto>.Success(MapToDto(phone));
    }

    /// <summary>
    /// Executes the archive Phone Async operation for phone Service.
    /// </summary>
    public async Task<ServiceResponse> ArchivePhoneAsync(int id)
    {
        var phone = await dbContext.Phones.FirstOrDefaultAsync(p => p.Id == id);
        if (phone is null)
            return ServiceResponse.Failure(ServiceResponseStatusCodes.NotFound, ServiceResponseMessages.PhoneNotFound);

        phone.IsActive = false;
        await dbContext.SaveChangesAsync();
        return ServiceResponse.Success();
    }

    /// <summary>
    /// Maps to Dto as part of the phone Service workflow.
    /// </summary>
    private static PhoneDto MapToDto(Phone p) => new()
    {
        Id = p.Id,
        Brand = p.Brand,
        Model = p.Model,
        IndicativePrice = p.IndicativePrice,
        Currency = p.Currency,
        Processor = p.Processor,
        Ram = p.Ram,
        Storage = p.Storage,
        Camera = p.Camera,
        Battery = p.Battery,
        Display = p.Display,
        SpecsSummary = p.SpecsSummary,
        IsNew = p.IsNew,
        IsActive = p.IsActive
    };
}
