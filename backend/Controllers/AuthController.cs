using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TricountApp.Models;

namespace TricountApp.Controllers;

[ApiController]
[Route("rpc")]
public class AuthController : ControllerBase
{
    private readonly TricountContext _db;

    public AuthController(TricountContext db) => _db = db;

    //LoginReq represente ce que le client envoie dans le body du POST
    public record LoginReq(string Email, string Password);

    //AuthReq represente ce que l'Api renvoie si le login reussit
    public record AuthRes(int Id, string Email, string Name, string? Iban, string Role);

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthRes>> Login([FromBody] LoginReq req)
    {
        // verifie que l'email et le password ne sont pas vide si non erreur
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password))
        {
            return BadRequest("Email and Password are required");
        }

        var email = req.Email.Trim(); //delete les espaces pour eviter les erreurs
        var user = await _db
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(u => EF.Functions.ILike(u.Email, email));

        if (user is null || user.Password != req.Password)
            return Unauthorized("Invalide email or password");

        //renvoie une reponse reussi à Postman avec en option un contenue JSON
        return Ok(new AuthRes(user.Id, user.Email, user.Name, user.Iban, user.Role));
    }
}
