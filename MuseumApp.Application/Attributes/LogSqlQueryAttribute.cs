using MuseumApp.Application.Services;

namespace MuseumApp.Application.Attributes;

[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
public class LogSqlQueryAttribute : Attribute
{
    public string Operation { get; }
    public string Description { get; }
    public string? GroupByField { get; set; }

    public LogSqlQueryAttribute(string operation, string description)
    {
        Operation = operation;
        Description = description;
    }
}