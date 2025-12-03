using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MuseumApp.Application.Services;
using MuseumApp.Application.Attributes;
using System.Diagnostics;

namespace MuseumApp.Api.Filters;

public class SqlQueryLoggingFilter : IAsyncActionFilter
{
    private readonly IQueryLoggerService _queryLoggerService;
    private readonly ILogger<SqlQueryLoggingFilter> _logger;

    public SqlQueryLoggingFilter(IQueryLoggerService queryLoggerService, ILogger<SqlQueryLoggingFilter> logger)
    {
        _queryLoggerService = queryLoggerService;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var logAttribute = context.ActionDescriptor.EndpointMetadata
            .FirstOrDefault(em => em is LogSqlQueryAttribute) as LogSqlQueryAttribute;

        if (logAttribute != null)
        {
            var stopwatch = Stopwatch.StartNew();

            try
            {
                var resultContext = await next();
                stopwatch.Stop();

                var controllerName = context.Controller.GetType().Name.Replace("Controller", "");
                var actionName = context.ActionDescriptor.RouteValues["action"];

                var sqlQuery = GenerateSqlDescription(controllerName, actionName, logAttribute.Operation, context.ActionArguments);

                await _queryLoggerService.LogQueryAsync(
                    queryType: logAttribute.Operation,
                    queryText: sqlQuery,
                    tableName: controllerName,
                    groupByField: logAttribute.GroupByField ?? "N/A",
                    executionTimeMs: (int)stopwatch.ElapsedMilliseconds,
                    affectedRows: EstimateAffectedRows(resultContext, logAttribute.Operation),
                    userAgent: context.HttpContext.Request.Headers["User-Agent"].ToString(),
                    ipAddress: context.HttpContext.Connection.RemoteIpAddress?.ToString()
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to log SQL query for {Controller}.{Action}",
                    context.Controller.GetType().Name, context.ActionDescriptor.DisplayName);
            }
        }
        else
        {
            await next();
        }
    }

    private string GenerateSqlDescription(string controller, string action, string operation, IDictionary<string, object> parameters)
    {
        var sqlOperation = operation.ToUpper() switch
        {
            "SELECT" => "SELECT",
            "INSERT" => "INSERT",
            "UPDATE" => "UPDATE",
            "DELETE" => "DELETE",
            "GROUP BY" => "SELECT ... GROUP BY",
            _ => operation.ToUpper()
        };

        var paramDesc = parameters.Any()
            ? $" з параметрами: {string.Join(", ", parameters.Select(p => $"{p.Key}={p.Value}"))}"
            : "";

        return $"{sqlOperation} з таблиці {controller}.{action}{paramDesc}";
    }

    private int EstimateAffectedRows(ActionExecutedContext resultContext, string operation)
    {
        return operation.ToUpper() switch
        {
            "SELECT" => resultContext.Result is ObjectResult obj ? (obj.Value as IEnumerable<object>)?.Count() ?? 1 : 1,
            "INSERT" => 1,
            "UPDATE" => 1,
            "DELETE" => 1,
            "GROUP BY" => resultContext.Result is ObjectResult groupObj ? (groupObj.Value as IEnumerable<object>)?.Count() ?? 1 : 1,
            _ => 1
        };
    }
}