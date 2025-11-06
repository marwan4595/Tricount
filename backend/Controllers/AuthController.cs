using System.IdentityModel.Tokens.Jwt;
using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TricountApp.Models;
using TricountApp.Models.Entities;

namespace TricountApp.Controllers;

[ApiController]
[Route("rpc")]
public class AuthController : ControllerBase
{
    private readonly TricountContext _db;
    private readonly IConfiguration _config; // pour lire la clé du token

    public AuthController(TricountContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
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
            return Ok(new
            {
                code = "28P01",
                details = (string?)null,
                hint = (string?)null,
                message = "invalid user or password"
            });
        }

        var email = req.Email.Trim(); //delete les espaces pour eviter les erreurs
        // On cherche l’utilisateur correspondant à l’email
        var user = await _db
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(u => EF.Functions.ILike(u.Email, email));

        if (user is null || user.Password != req.Password)
            return Ok(new
            {
                code = "28P01",
                details = (string?)null,
                hint = (string?)null,
                message = "invalid user or password"
            });

        // si pas d'erreur on génère un token
        var token = GenerateJwtToken(user);

        //renvoie une reponse reussi à Postman avec en option un contenue JSON
        return Ok(new TokenRes(token));
    }

    public record SignupReq(string Email, string Password, string Name, string? Iban);

    [HttpPost("signup")]
    [AllowAnonymous]
    public async Task<IActionResult> Signup([FromBody] SignupReq req)
    {
        // quelques validations
        if (
            string.IsNullOrWhiteSpace(req.Email)
            || string.IsNullOrWhiteSpace(req.Password)
            || string.IsNullOrWhiteSpace(req.Name)
        )
            return BadRequest("un probleme avec l'email ou le password ou le Name");
        if (req.Password.Length < 3)
            return BadRequest("le password doit etre superieur ou egale à 3 caracteres ");

        var email = req.Email.Trim();
        var name = req.Name.Trim();
        var iban = string.IsNullOrWhiteSpace(req.Iban) ? null : req.Iban.Trim();

        //Email unique :
        var emailTaken = await _db
            .Users.AsNoTracking()
            .AnyAsync(u => EF.Functions.ILike(u.Email, email));
        if (emailTaken)
            return Conflict("Email deja existant");

        //Name unique :
        var nameTaken = await _db
            .Users.AsNoTracking()
            .AnyAsync(u => EF.Functions.ILike(u.Name, name));
        if (nameTaken)
            return Conflict("Name deja existant");

        var user = new User {
            Email = email,
            Password = req.Password,
            Name = name,
            Iban = iban,
            Role = "basic_user",
        };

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
