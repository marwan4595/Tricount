using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TricountApp.Helpers;
using TricountApp.Models;
using TricountApp.Models.Entities;

namespace TricountApp.Controllers;

[ApiController]
[Route("rpc")]
public class AuthController : ControllerBase
{
    private readonly TricountContext _db;
    private readonly IConfiguration _config; // pour lire la clé du token
    private readonly IValidator<User> _userValidator;

    public AuthController(TricountContext db, IConfiguration config, IValidator<User> userValidator)
    {
        _db = db;
        _config = config;
        _userValidator = userValidator;
    }

    //LoginReq represente ce que le client envoie dans le body du POST
    public record LoginReq(string Email, string Password);

    //AuthReq represente ce que l'Api renvoie si le login reussit
    public record TokenRes(string Token);

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenRes>> Login([FromBody] LoginReq req)
    {
        // verifie que l'email et le password ne sont pas vide si non erreur
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password))
        {
            return StatusCode(403, new { Message = "invalid email or password" });
        }

        var email = req.Email.Trim(); //delete les espaces pour eviter les erreurs
        // On cherche l’utilisateur correspondant à l’email
        var user = await _db
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(u => EF.Functions.ILike(u.Email, email));

        if (user is null || !PasswordHasher.Verify(user.Password, req.Password))
        {
            return StatusCode(403, new { message = "invalid user or password" });
        }

        // si pas d'erreur on génère un token
        var token = GenerateJwtToken(user);

        //renvoie une reponse reussi à Postman avec en option un contenue JSON
        return Ok(new TokenRes(token));
    }

    public record SignupReq(
        string Email,
        string Password,
        [property: JsonPropertyName("full_name")] string FullName,
        string? Iban
    );

    [HttpPost("signup")]
    [AllowAnonymous]
    public async Task<IActionResult> Signup([FromBody] SignupReq req)
    {
        var user = new User
        {
            Email = req.Email,
            Password = req.Password,
            Name = req.FullName,
            Iban = req.Iban,
            Role = Roles.BasicUser,
        };

        //valider via FluentValidation
        var validation = await _userValidator.ValidateAsync(user);

        if (!validation.IsValid)
        {
            return BadRequest(
                new
                {
                    message = "ne respecte pas les conditions du validateur",
                    // si tu veux, tu peux ajouter les détails :
                    // errors = validation.Errors.Select(e => new { field = e.PropertyName, error = e.ErrorMessage })
                }
            );
        }

        //Email unique :
        var emailTaken = await _db
            .Users.AsNoTracking()
            .AnyAsync(u => EF.Functions.ILike(u.Email, req.Email));
        if (emailTaken)
            return Conflict(new { message = "Email deja existant" });

        //Name unique :
        var nameTaken = await _db
            .Users.AsNoTracking()
            .AnyAsync(u => EF.Functions.ILike(u.Name, req.FullName));
        if (nameTaken)
            return Conflict(new { message = "Name deja existant" });

        user.Password = PasswordHasher.Hash(req.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        // ne rien renvoyer si ok
        return NoContent();
    }

    // Génération du JWT
    private string GenerateJwtToken(User user)
    {
        // On récupère la clé définie dans Program.cs
        var key = Encoding.ASCII.GetBytes("my-super-secret-key my-super-secret-key");

        // Les claims = infos contenues dans le token
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), // identifiant unique
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Role, user.Role),
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256Signature
            ),
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        // Retourne le token en string
        return tokenHandler.WriteToken(token);
    }
}
