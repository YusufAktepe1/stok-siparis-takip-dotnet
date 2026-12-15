using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using StokSiparis.Core.Exceptions;

namespace StokSiparis.Api.Infrastructure;

// Merkezi hata yönetimi: hiçbir controller'da try/catch yazmıyoruz.
// Fırlatılan her hata burada yakalanır ve standart bir "ProblemDetails" JSON'una çevrilir:
//   { "status": 404, "title": "Kayıt bulunamadı", "detail": "5 numaralı ürün bulunamadı." }
public class GlobalExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        var problem = exception switch
        {
            NotFoundException e => Problem(StatusCodes.Status404NotFound, "Kayıt bulunamadı", e.Message),

            InsufficientStockException e => WithShortages(
                Problem(StatusCodes.Status409Conflict, "Stok yetersiz", e.Message), e),

            BusinessRuleException e => Problem(StatusCodes.Status400BadRequest, "İş kuralı ihlali", e.Message),

            ConflictException e => Problem(StatusCodes.Status409Conflict, "Çakışma", e.Message),

            DbUpdateConcurrencyException => Problem(StatusCodes.Status409Conflict, "Kayıt değişmiş",
                "Kayıt siz işlem yaparken başka biri tarafından değiştirildi. Listeyi yenileyip tekrar deneyin."),

            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } =>
                Problem(StatusCodes.Status409Conflict, "Çakışma", "Aynı değere sahip bir kayıt zaten var."),

            DbUpdateException { InnerException: SqlException { Number: 547 } } =>
                Problem(StatusCodes.Status400BadRequest, "Veritabanı kuralı",
                    "İşlem veritabanı kurallarına takıldı (ilişkili kayıt veya geçersiz değer)."),

            FormatException e => Problem(StatusCodes.Status400BadRequest, "Geçersiz değer", e.Message),

            // Beklenmeyen hata: ayrıntıyı LOG'a yaz, kullanıcıya iç ayrıntı (stack trace, SQL) GÖSTERME
            _ => null
        };

        if (problem is null)
        {
            logger.LogError(exception, "Beklenmeyen hata: {Path}", httpContext.Request.Path);
            problem = Problem(StatusCodes.Status500InternalServerError, "Sunucu hatası",
                "Beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin.");
        }
        else
        {
            logger.LogWarning("İstek reddedildi ({Status}): {Message}", problem.Status, problem.Detail);
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static ProblemDetails Problem(int status, string title, string detail) =>
        new() { Status = status, Title = title, Detail = detail };

    private static ProblemDetails WithShortages(ProblemDetails problem, InsufficientStockException e)
    {
        problem.Extensions["shortages"] = e.Shortages;   // eksik ürünlerin listesi de JSON'da gider
        return problem;
    }
}
