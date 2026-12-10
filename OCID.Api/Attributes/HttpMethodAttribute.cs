using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Mvc.Routing;

namespace OCID.Api.Attributes;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class HttpQueryAttribute : HttpMethodAttribute
{
    private static readonly string[] SupportedMethods = ["QUERY"];

    public HttpQueryAttribute() : base(SupportedMethods) { }

    public HttpQueryAttribute([StringSyntax("Route")] string template)
        : base(SupportedMethods, template) { }
}