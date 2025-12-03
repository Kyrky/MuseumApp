using MuseumApp.Domain.Entity;

namespace MuseumApp.Application.Services;

public interface ICookieQueryStorageService
{
    void StoreQueryInCookie(QueryLog queryLog);
    IEnumerable<QueryLog> GetQueriesFromCookie();
    QueryLogStatistics GetStatisticsFromCookie();
    void ClearCookieData();
    void AddPlaceholderData();
}