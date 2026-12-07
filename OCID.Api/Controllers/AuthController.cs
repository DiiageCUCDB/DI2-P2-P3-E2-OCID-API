using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using OCID.Api.Attributes;
using OCID.Application.Interfaces;
using OCID.Domain.Dto;

namespace OCID.Api.Controllers;

/// <summary>Read-only endpoints for audit auth.</summary>
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class AuthController : BaseController
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth, ILogService logs) : base(logs) => _auth = auth;

    ///
    /// Login
    ///


    /// Register
    ///


    ///
    /// me
    ///


    ///
    /// refresh
    ///


    ///
    /// 2mfa
    ///


    ///
    /// passkey
    ///

    ///
    /// connecteur
    ///
}